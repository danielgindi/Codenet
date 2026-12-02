using System;

namespace Codenet.IO;

public class TemporaryFileDeleter : IDisposable
{
    private string? _LocalFilePath;

    /// <summary>
    /// Path of the file to delete, or <c>null</c> once it was deleted or released via <see cref="DoNotDelete"/>.
    /// </summary>
    public string? LocalFilePath
    {
        get { return _LocalFilePath; }
    }
    public TemporaryFileDeleter(string localFilePath)
    {
        _LocalFilePath = localFilePath;
    }

    ~TemporaryFileDeleter()
    {
        Dispose(false);
    }

    public void DeleteFile()
    {
        string? path = _LocalFilePath;
        _LocalFilePath = null;
        if (path == null) return;
        System.IO.File.Delete(path);
    }
    public void DoNotDelete()
    {
        _LocalFilePath = null;
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }
    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
        }
        // Now clean up Native Resources (Pointers)
        try
        {
            DeleteFile();
        }
        catch { }
    }
}
