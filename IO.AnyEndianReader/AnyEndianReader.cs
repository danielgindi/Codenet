using System;
using System.IO;

namespace Codenet.IO;

public class AnyEndianReader : IDisposable
{
    private Stream? _Stream;
    private bool _LittleEndian = true;
    private bool _LeaveOpen = false;
    private byte[] _Buffer = new byte[8]; // large enough for 64-bit reads
    static private byte[]? _StretchingBuffer;

    public AnyEndianReader(Stream input)
        : this(input, false)
    {
    }

    public AnyEndianReader(Stream input, bool leaveOpen)
    {
        _Stream = input;
        _LeaveOpen = leaveOpen;
    }

    public virtual void Close()
    {
        this.Dispose(true);
    }

    #region IDisposable

    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            Stream? mStream = _Stream;
            _Stream = null;
            if (mStream != null && !_LeaveOpen)
            {
                mStream.Close();
            }
        }
        _Stream = null;
    }

    public void Dispose()
    {
        this.Dispose(true);
    }

    #endregion

    #region Properties

    public bool LittleEndian
    {
        get { return _LittleEndian; }
        set { _LittleEndian = value; }
    }

    /// <summary>
    /// The underlying stream, or <c>null</c> once this reader has been disposed.
    /// </summary>
    public virtual Stream? BaseStream
    {
        get { return this._Stream; }
    }

    /// <summary>
    /// The underlying stream for internal reads; throws if this reader has been disposed.
    /// </summary>
    private Stream Stream
    {
        get { return _Stream ?? throw new ObjectDisposedException(nameof(AnyEndianReader)); }
    }

    #endregion

    #region Readers

    /// <summary>
    /// Reads exactly <paramref name="count"/> bytes unless the stream ends first (a single Stream.Read may return fewer).
    /// At end of stream, the rest of the buffer is zeroed, so numeric reads yield 0 like <see cref="ReadByte"/> does.
    /// </summary>
    /// <returns>The number of bytes actually read</returns>
    private int FillBuffer(byte[] buffer, int count)
    {
        var stream = Stream;
        int total = 0;
        while (total < count)
        {
            int read = stream.Read(buffer, total, count - total);
            if (read == 0) break;
            total += read;
        }

        if (total < count)
            Array.Clear(buffer, total, count - total);

        return total;
    }

    /// <returns>The bytes read, or <c>null</c> if fewer than <paramref name="length"/> bytes were available</returns>
    public virtual byte[]? ReadBytes(int length)
    {
        if (length > 64)
        {
            byte[] bytes = new byte[length];
            if (FillBuffer(bytes, length) == length)
            {
                return bytes;
            }
        }
        else
        {
            if (_StretchingBuffer == null || _StretchingBuffer.Length < length)
            {
                _StretchingBuffer = new byte[length];
            }
            if (FillBuffer(_StretchingBuffer, length) == length)
            {
                return _StretchingBuffer;
            }
        }
        return null;
    }

    public virtual byte ReadByte()
    {
        int value = Stream.ReadByte();
        return value == -1 ? (byte)0 : (byte)value;
    }

    public virtual sbyte ReadSByte()
    {
        int value = Stream.ReadByte();
        return value == -1 ? (sbyte)0 : (sbyte)value;
    }

    public virtual Int16 ReadInt16()
    {
        FillBuffer(_Buffer, 2);
        if (_LittleEndian)
        {
            return (short)(_Buffer[0] | _Buffer[1] << 8);
        }
        else
        {
            return (short)(_Buffer[1] | _Buffer[0] << 8);
        }
    }

    public virtual UInt16 ReadUInt16()
    {
        FillBuffer(_Buffer, 2);
        if (_LittleEndian)
        {
            return (UInt16)(_Buffer[0] | _Buffer[1] << 8);
        }
        else
        {
            return (UInt16)(_Buffer[1] | _Buffer[0] << 8);
        }
    }

    public virtual Int32 ReadInt32()
    {
        FillBuffer(_Buffer, 4);
        if (_LittleEndian)
        {
            return (Int32)(_Buffer[0] | _Buffer[1] << 8 | _Buffer[2] << 16 | _Buffer[3] << 24);
        }
        else
        {
            return (Int32)(_Buffer[3] | _Buffer[2] << 8 | _Buffer[1] << 16 | _Buffer[0] << 24);
        }
    }

    public virtual UInt32 ReadUInt32()
    {
        FillBuffer(_Buffer, 4);
        if (_LittleEndian)
        {
            return (UInt32)(_Buffer[0] | _Buffer[1] << 8 | _Buffer[2] << 16 | _Buffer[3] << 24);
        }
        else
        {
            return (UInt32)(_Buffer[3] | _Buffer[2] << 8 | _Buffer[1] << 16 | _Buffer[0] << 24);
        }
    }

    public virtual Int64 ReadInt64()
    {
        return unchecked((Int64)ReadRawUInt64());
    }

    public virtual UInt64 ReadUInt64()
    {
        return ReadRawUInt64();
    }

    /// <summary>
    /// Reads 8 bytes and assembles them in 64-bit arithmetic (int shifts of 32+ bits would wrap around).
    /// </summary>
    private UInt64 ReadRawUInt64()
    {
        FillBuffer(_Buffer, 8);

        UInt64 value = 0;
        if (_LittleEndian)
        {
            for (int i = 7; i >= 0; i--)
                value = value << 8 | _Buffer[i];
        }
        else
        {
            for (int i = 0; i < 8; i++)
                value = value << 8 | _Buffer[i];
        }
        return value;
    }

    #endregion
}
