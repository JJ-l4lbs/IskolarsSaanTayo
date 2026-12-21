using System;

namespace IskolarsSaanTayo.Exceptions;

public class StorageReadException : Exception
{
    public StorageReadException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public StorageReadException(string message)
        : base(message)
    {
    }
}
