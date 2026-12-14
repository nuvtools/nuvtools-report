using System.Text;

namespace NuvTools.Report.Sheet.Csv;

/// <summary>
/// Splits CSV text into records one at a time, without holding more than one record in memory.
/// Follows RFC 4180: a field may be quoted, a doubled quote inside a quoted field is one quote, and a
/// quoted field may contain the delimiter and line breaks. A record ends at <c>\r\n</c>, <c>\n</c> or
/// <c>\r</c> outside quotes.
/// </summary>
internal sealed class CsvTokenizer(TextReader reader, string delimiter, bool handleQuotedFields)
{
    private const int BufferSize = 1 << 16;

    private readonly char[] _buffer = new char[BufferSize];
    private readonly StringBuilder _field = new();
    private readonly List<string> _fields = [];
    private int _position;
    private int _length;
    private bool _endOfInput;
    private bool _atStart = true;

    /// <summary>
    /// The physical line (1-based) on which the record last returned by <see cref="TryRead"/> starts.
    /// </summary>
    public int RecordLine { get; private set; }

    /// <summary>
    /// Whether the record last returned was a line with nothing on it (not even a quoted empty field).
    /// </summary>
    public bool RecordWasBlankLine { get; private set; }

    private int _line = 1;

    /// <summary>
    /// Reads the next record. Returns <c>false</c> at the end of the input.
    /// </summary>
    public bool TryRead(out string[] fields)
    {
        _fields.Clear();
        _field.Clear();
        RecordLine = _line;

        if (!Ensure(1))
        {
            fields = [];
            return false;
        }

        if (_atStart)
        {
            _atStart = false;
            if (_buffer[_position] == '﻿')
            {
                _position++;
                if (!Ensure(1))
                {
                    fields = [];
                    return false;
                }
            }
        }

        var anyContent = false;

        while (true)
        {
            // Start of a field.
            if (handleQuotedFields && Ensure(1) && _buffer[_position] == '"')
            {
                anyContent = true;
                _position++;
                ReadQuoted();
            }

            // Unquoted part (the whole field, or what trails a closing quote).
            while (true)
            {
                if (!Ensure(1))
                {
                    EndField();
                    return Finish(anyContent, out fields);
                }

                var c = _buffer[_position];

                if (c == '\n' || c == '\r')
                {
                    _position++;
                    if (c == '\r' && Ensure(1) && _buffer[_position] == '\n')
                        _position++;
                    _line++;
                    EndField();
                    return Finish(anyContent, out fields);
                }

                if (IsDelimiterHere())
                {
                    anyContent = true;
                    _position += delimiter.Length;
                    EndField();
                    break;
                }

                anyContent = true;
                _field.Append(c);
                _position++;
            }
        }
    }

    private void ReadQuoted()
    {
        while (Ensure(1))
        {
            var c = _buffer[_position];

            if (c == '"')
            {
                if (Ensure(2) && _buffer[_position + 1] == '"')
                {
                    _field.Append('"');
                    _position += 2;
                    continue;
                }

                _position++;
                return;
            }

            if (c == '\n')
                _line++;
            else if (c == '\r' && !(Ensure(2) && _buffer[_position + 1] == '\n'))
                _line++;

            _field.Append(c);
            _position++;
        }
    }

    private bool IsDelimiterHere()
    {
        if (_buffer[_position] != delimiter[0])
            return false;

        if (delimiter.Length == 1)
            return true;

        if (!Ensure(delimiter.Length))
            return false;

        for (var i = 1; i < delimiter.Length; i++)
        {
            if (_buffer[_position + i] != delimiter[i])
                return false;
        }

        return true;
    }

    private void EndField()
    {
        _fields.Add(_field.ToString());
        _field.Clear();
    }

    private bool Finish(bool anyContent, out string[] fields)
    {
        RecordWasBlankLine = !anyContent;
        fields = [.. _fields];
        return true;
    }

    /// <summary>
    /// Makes sure at least <paramref name="count"/> characters are buffered from the current position.
    /// Returns <c>false</c> when the input ends first.
    /// </summary>
    private bool Ensure(int count)
    {
        if (_length - _position >= count)
            return true;

        if (_endOfInput)
            return false;

        var remaining = _length - _position;
        if (remaining > 0)
            Array.Copy(_buffer, _position, _buffer, 0, remaining);

        _position = 0;
        _length = remaining;

        while (_length < count)
        {
            var read = reader.Read(_buffer, _length, _buffer.Length - _length);
            if (read == 0)
            {
                _endOfInput = true;
                break;
            }

            _length += read;
        }

        return _length - _position >= count;
    }
}
