using System.Net;
using System.Text;

namespace SufiChain.SufiPlatform.SufiOSS.Edge;

public static class MdnsPackets
{
    public static bool TryReadQuestion(ReadOnlySpan<byte> message, out string name, out ushort type, out int questionEnd)
    {
        name = string.Empty;
        type = 0;
        questionEnd = 0;
        if (message.Length < 12)
        {
            return false;
        }

        var flags = (ushort)((message[2] << 8) | message[3]);
        if ((flags & 0x8000) != 0)
        {
            return false;
        }

        var questions = (ushort)((message[4] << 8) | message[5]);
        if (questions < 1)
        {
            return false;
        }

        if (!TryDecodeName(message, 12, out name, out var offset))
        {
            return false;
        }

        if (offset + 4 > message.Length)
        {
            return false;
        }

        type = (ushort)((message[offset] << 8) | message[offset + 1]);
        questionEnd = offset + 4;
        return true;
    }

    public static byte[] CreateQuery(string host)
    {
        var name = EncodeName(host);
        var packet = new byte[12 + name.Length + 4];
        packet[5] = 1;
        name.CopyTo(packet.AsSpan(12));
        var offset = 12 + name.Length;
        packet[offset + 1] = 1;
        packet[offset + 3] = 1;
        return packet;
    }

    public static bool TryReadAAnswer(ReadOnlySpan<byte> message, out string name, out IPAddress address)
    {
        name = string.Empty;
        address = IPAddress.None;
        if (message.Length < 12)
        {
            return false;
        }

        var flags = (ushort)((message[2] << 8) | message[3]);
        if ((flags & 0x8000) == 0)
        {
            return false;
        }

        var questions = (ushort)((message[4] << 8) | message[5]);
        var answers = (ushort)((message[6] << 8) | message[7]);
        var offset = 12;
        for (var index = 0; index < questions; index++)
        {
            if (!TryDecodeName(message, offset, out _, out offset) || offset + 4 > message.Length)
            {
                return false;
            }

            offset += 4;
        }

        for (var index = 0; index < answers; index++)
        {
            if (!TryDecodeName(message, offset, out var answerName, out offset) || offset + 10 > message.Length)
            {
                return false;
            }

            var type = (ushort)((message[offset] << 8) | message[offset + 1]);
            var length = (ushort)((message[offset + 8] << 8) | message[offset + 9]);
            offset += 10;
            if (offset + length > message.Length)
            {
                return false;
            }

            if (type == 1 && length == 4)
            {
                name = answerName;
                address = new IPAddress(message.Slice(offset, 4));
                return true;
            }

            offset += length;
        }

        return false;
    }

    public static byte[] CreateAResponse(ReadOnlySpan<byte> query, string host, IPAddress address, int questionEnd)
    {
        var answerName = EncodeName(host);
        var packet = new byte[12 + (questionEnd - 12) + answerName.Length + 14];
        query[..2].CopyTo(packet);
        packet[2] = 0x84;
        packet[3] = 0x00;
        packet[4] = 0x00;
        packet[5] = 0x01;
        packet[6] = 0x00;
        packet[7] = 0x01;
        query.Slice(12, questionEnd - 12).CopyTo(packet.AsSpan(12));
        var cursor = questionEnd;
        answerName.CopyTo(packet.AsSpan(cursor));
        cursor += answerName.Length;
        packet[cursor++] = 0x00;
        packet[cursor++] = 0x01;
        packet[cursor++] = 0x80;
        packet[cursor++] = 0x01;
        packet[cursor++] = 0x00;
        packet[cursor++] = 0x00;
        packet[cursor++] = 0x00;
        packet[cursor++] = 0x78;
        packet[cursor++] = 0x00;
        packet[cursor++] = 0x04;
        address.GetAddressBytes().CopyTo(packet.AsSpan(cursor));
        return packet;
    }

    public static byte[] EncodeName(string name)
    {
        using var stream = new MemoryStream();
        foreach (var label in name.Split('.', StringSplitOptions.RemoveEmptyEntries))
        {
            var bytes = Encoding.ASCII.GetBytes(label);
            stream.WriteByte((byte)bytes.Length);
            stream.Write(bytes);
        }

        stream.WriteByte(0);
        return stream.ToArray();
    }

    public static bool TryDecodeName(ReadOnlySpan<byte> message, int offset, out string name, out int end)
    {
        name = string.Empty;
        end = offset;
        var labels = new List<string>();
        var jumped = false;
        var guard = 0;
        while (guard++ < 20 && offset < message.Length)
        {
            var length = message[offset];
            if (length == 0)
            {
                if (!jumped)
                {
                    end = offset + 1;
                }

                name = string.Join('.', labels).ToLowerInvariant();
                return true;
            }

            if ((length & 0xC0) == 0xC0)
            {
                if (offset + 1 >= message.Length)
                {
                    return false;
                }

                var pointer = ((length & 0x3F) << 8) | message[offset + 1];
                if (!jumped)
                {
                    end = offset + 2;
                }

                offset = pointer;
                jumped = true;
                continue;
            }

            offset += 1;
            if (offset + length > message.Length)
            {
                return false;
            }

            labels.Add(Encoding.ASCII.GetString(message.Slice(offset, length)));
            offset += length;
            if (!jumped)
            {
                end = offset;
            }
        }

        return false;
    }
}
