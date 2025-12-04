// See https://aka.ms/new-console-template for more information
using System.Text;

string sourcePath = args.Length > 0 ? args[0] : "No source path provided";
string replicaPath = args.Length > 1 ? args[1] : "No replica path provided";
int interval = args.Length > 2 && int.TryParse(args[2], out int parsedInterval) ? parsedInterval : 0;
string logPath = args.Length > 3 ? args[3] : "No log path provided";

Console.WriteLine($"Source: {sourcePath}\nReplica: {replicaPath}\nInterval: {interval}\nLog: {logPath}");

DirectoryInfo sourceDir = new DirectoryInfo(sourcePath);
DirectoryInfo replicaDir = new DirectoryInfo(replicaPath);

StringBuilder logBuilder = new StringBuilder();
logBuilder.AppendLine($"Synchronization started at {DateTime.Now} between {sourcePath} and {replicaPath}");

while (true)
{
    SynchronizeFiles(sourcePath, replicaPath);
    System.Threading.Thread.Sleep(interval * 1000);
}

void SynchronizeFiles(string _sourceDir, string _replicaDir)
{
    string[] sourceFiles = Directory.GetFiles(_sourceDir);
    string[] sourceSubDirs = Directory.GetDirectories(_sourceDir);
    string[] replicaFiles = Directory.GetFiles(_replicaDir);
    string[] replicaSubDirs = Directory.GetDirectories(_replicaDir);

    foreach (string sourcefile in sourceFiles)
    {
        string replicaFilePath = Path.Combine(_replicaDir, Path.GetFileName(sourcefile));

        if (!File.Exists(replicaFilePath))
        {
            File.Copy(sourcefile, replicaFilePath, true);
            Console.WriteLine("Copying file: " + sourcefile);
            logBuilder.AppendLine($"Copied file: {sourcefile} to {_replicaDir}");
        }
        else
        {
            foreach (string replicafile in replicaFiles)
            {
                if (!File.Exists(Path.Combine(_sourceDir, Path.GetFileName(replicafile))))
                {
                    File.Delete(replicafile);
                    Console.WriteLine("Deleting file: " + replicafile);
                    logBuilder.AppendLine($"Deleted file: {replicafile} as it does not exist in source");
                }

                if (Path.GetFileName(sourcefile) == Path.GetFileName(replicafile))
                {
                    if (CalculateMD5(sourcefile) != CalculateMD5(replicafile))
                    {
                        Console.WriteLine("Updating file: " + replicafile);
                        logBuilder.AppendLine($"Updated file: {replicafile} from source: {sourcefile}");
                        File.Copy(sourcefile, replicafile, true);
                    }
                    break;
                }
            }
        }
    }

    foreach (string sourceSubDir in sourceSubDirs)
    {
        string replicaSubDirPath = Path.Combine(_replicaDir, Path.GetFileName(sourceSubDir));

        if (!Directory.Exists(replicaSubDirPath))
        {
            Directory.CreateDirectory(replicaSubDirPath);
            Console.WriteLine("Creating directory: " + replicaSubDirPath);
            logBuilder.AppendLine($"Created directory: {replicaSubDirPath}");
            SynchronizeFiles(sourceSubDir, replicaSubDirPath);
        }
        else
        {
            SynchronizeFiles(Path.Combine(_sourceDir, Path.GetFileName(sourceSubDir)), replicaSubDirPath);
        }
    }

    foreach (string replicaSubDir in replicaSubDirs)
    {
        if (!Directory.Exists(Path.Combine(_sourceDir, Path.GetFileName(replicaSubDir))))
        {
            Directory.Delete(replicaSubDir, true);
            Console.WriteLine("Deleting directory: " + replicaSubDir);
            logBuilder.AppendLine($"Deleted directory: {replicaSubDir} as it does not exist in source");
        }
    }

    File.AppendAllText(Path.Combine(logPath, "log.txt"), logBuilder.ToString());
    logBuilder.Clear();
}

string CalculateMD5(string fileName)
{
    using (var md5 = System.Security.Cryptography.MD5.Create())
    {
        using (var stream = File.OpenRead(fileName))
        {
            var hash = md5.ComputeHash(stream);
            return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
        }
    }
}