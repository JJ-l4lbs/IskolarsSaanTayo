using System;

namespace IskolarsSaanTayo.Exceptions;

public class StorageWriteException : Exception
{
    public StorageWriteException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public StorageWriteException(string message)
        : base(message)
    {
    }
}
