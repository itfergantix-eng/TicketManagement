using Microsoft.Data.Sqlite;

namespace ITWorkboard.Storage;

public sealed partial class WorkboardDatabase
{
    private string RecoveryMarker => Path.Combine(paths.Root, "recovery.pending");

    public string Recover(RestorePreview preview) => Recover(preview, null);

    internal string Recover(RestorePreview preview, Action<string>? checkpoint)
    {
        lock (maintenance)
        {
            if (File.Exists(RecoveryMarker))
                throw new InvalidOperationException("Pemulihan masih tertunda. Gunakan Coba lagi untuk melanjutkan.");
            if (!File.Exists(paths.Database))
                throw new InvalidOperationException("Database aktif tidak ditemukan.");
            if (!IsCorrupt())
                throw new InvalidOperationException("Database aktif dapat dibaca. Gunakan Pulihkan di Pengaturan.");

            var id = Guid.NewGuid().ToString("N");
            var (stage, quarantine) = RecoveryFolders(id);
            Directory.CreateDirectory(stage);
            using (var source = Open(preview.Staged.Database, SqliteOpenMode.ReadOnly))
                PublishBackup(source, Path.Combine(stage, "workboard.db"), DefaultMigrations.Length);
            AtomicExport.WriteText(RecoveryMarker, id, utf8Bom: false);
            checkpoint?.Invoke("prepared");
            ResumeRecovery(checkpoint);
            return quarantine;
        }
    }

    private (string Stage, string Quarantine) RecoveryFolders(string id) =>
        (Path.Combine(paths.Root, "recovery-" + id), Path.Combine(paths.Root, "quarantine-" + id));

    private bool IsCorrupt()
    {
        try
        {
            using var active = Open(paths.Database, SqliteOpenMode.ReadOnly);
            var version = ReadVersion(active);
            if (version < 1 || version > DefaultMigrations.Length) return false;
            VerifyIntegrity(active, full: true);
            VerifyBusinessData(active, version);
            return false;
        }
        catch (Exception error) when (error is SqliteException { SqliteErrorCode: 11 or 26 or 1 } or InvalidDataException)
        {
            return true;
        }
    }

    private void ResumeRecovery(Action<string>? checkpoint = null)
    {
        if (!File.Exists(RecoveryMarker)) return;

        var id = File.ReadAllText(RecoveryMarker);
        if (!Guid.TryParseExact(id, "N", out _))
            throw new InvalidDataException("Marker pemulihan tidak valid. Pertahankan folder data dan karantina.");
        var (stage, quarantine) = RecoveryFolders(id);
        var stageExists = Directory.Exists(stage);
        var quarantineExists = Directory.Exists(quarantine);
        var activeExists = Directory.Exists(paths.DataDirectory);
        if (!stageExists && !activeExists && quarantineExists)
        {
            Directory.Move(quarantine, paths.DataDirectory);
            File.Delete(RecoveryMarker);
            throw new InvalidDataException("Salinan staging hilang. Data lama dikembalikan untuk pemilihan backup ulang.");
        }
        if (!stageExists && activeExists && !quarantineExists && File.Exists(paths.Database))
        {
            File.Delete(RecoveryMarker);
            throw new InvalidDataException("Salinan staging hilang. Data lama dipertahankan. Pilih backup kembali.");
        }
        if (stageExists)
        {
            try
            {
                using var candidate = Open(Path.Combine(stage, "workboard.db"), SqliteOpenMode.ReadOnly);
                ValidateBackup(candidate, DefaultMigrations.Length);
            }
            catch (Exception error) when (error is InvalidDataException or SqliteException { SqliteErrorCode: 1 or 11 or 14 or 26 })
            {
                if (!activeExists && quarantineExists) Directory.Move(quarantine, paths.DataDirectory);
                if (Directory.Exists(paths.DataDirectory)) File.Delete(RecoveryMarker);
                throw new InvalidDataException("Salinan staging gagal diverifikasi. Pilih backup kembali.", error);
            }
            if (activeExists && !quarantineExists)
            {
                Directory.Move(paths.DataDirectory, quarantine);
                checkpoint?.Invoke("quarantined");
                activeExists = false;
                quarantineExists = true;
            }
            if (!activeExists && quarantineExists)
            {
                Directory.Move(stage, paths.DataDirectory);
                checkpoint?.Invoke("installed");
                activeExists = true;
                stageExists = false;
            }
        }
        if (stageExists || !activeExists || !quarantineExists || !File.Exists(paths.Database))
            throw new InvalidDataException("Pemulihan belum dapat dilanjutkan. Pertahankan folder data dan karantina.");

        try
        {
            using var installed = Open(paths.Database, SqliteOpenMode.ReadOnly);
            ValidateBackup(installed, DefaultMigrations.Length);
        }
        catch (Exception error) when (error is InvalidDataException or SqliteException { SqliteErrorCode: 1 or 11 or 26 })
        {
            Directory.Move(paths.DataDirectory, Path.Combine(paths.Root, "failed-recovery-" + id));
            Directory.Move(quarantine, paths.DataDirectory);
            File.Delete(RecoveryMarker);
            throw new InvalidDataException("Salinan terpasang gagal diverifikasi. Data lama dikembalikan.", error);
        }
        File.Delete(RecoveryMarker);
    }
}
