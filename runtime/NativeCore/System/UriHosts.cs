// Uri's hosts (TO-DO "Native C#: The Surface Report's Rest"): IPv4 addresses in .NET's lenient forms (octal, hex, fewer
// than four parts) or, for implicit files and CheckHostName, its strict one; IPv6 addresses written as .NET writes them
// (RFC 5952, an embedded IPv4 address where .NET keeps one); IDN names through ICU's UTS 46, as .NET's IdnMapping.
#nullable enable

namespace System
{
    using System;
    using System.Text;

    public partial class Uri
    {
        /// <summary>An IPv4 address as four decimals, or null: .NET's ParseNonCanonical when lenient, IsValidCanonical when not.</summary>
        static string? IPv4Canonical(string name, bool lenient)
        {
            long value;
            if (lenient)
            {
                value = IPv4Lenient(name);
                if (value < 0) return null;
            }
            else if (!IPv4Strict(name, 0, name.Length)) return null;
            else
            {
                value = 0;
                long part = 0;
                for (int i = 0; i < name.Length; i++)
                {
                    if (name[i] == '.')
                    {
                        value = (value << 8) | part;
                        part = 0;
                    }
                    else part = part * 10 + (name[i] - '0');
                }
                value = (value << 8) | part;
            }
            return ((value >> 24) & 0xFF).ToString() + "." + ((value >> 16) & 0xFF).ToString() + "."
                + ((value >> 8) & 0xFF).ToString() + "." + (value & 0xFF).ToString();
        }

        static long IPv4Lenient(string name)
        {
            long p0 = 0, p1 = 0, p2 = 0, p3 = 0;
            int dotCount = 0;
            int current = 0;
            int end = name.Length;
            bool atLeastOneChar = false;
            long currentValue = 0;
            for (; current < end; current++)
            {
                char ch = name[current];
                currentValue = 0;
                int numberBase = 10;
                if (ch == '0')
                {
                    numberBase = 8;
                    current++;
                    atLeastOneChar = true;
                    if (current < end)
                    {
                        ch = name[current];
                        if (ch == 'x' || ch == 'X')
                        {
                            numberBase = 16;
                            current++;
                            atLeastOneChar = false;
                        }
                    }
                }
                for (; current < end; current++)
                {
                    ch = name[current];
                    int digit;
                    if ((numberBase == 10 || numberBase == 16) && IsDigit(ch)) digit = ch - '0';
                    else if (numberBase == 8 && ch >= '0' && ch <= '7') digit = ch - '0';
                    else if (numberBase == 16 && ch >= 'a' && ch <= 'f') digit = ch + 10 - 'a';
                    else if (numberBase == 16 && ch >= 'A' && ch <= 'F') digit = ch + 10 - 'A';
                    else break;
                    currentValue = currentValue * numberBase + digit;
                    if (currentValue > 0xFFFFFFFFL) return -1;
                    atLeastOneChar = true;
                }
                if (current < end && name[current] == '.')
                {
                    if (dotCount >= 3 || !atLeastOneChar || currentValue > 0xFF) return -1;
                    if (dotCount == 0) p0 = currentValue;
                    else if (dotCount == 1) p1 = currentValue;
                    else p2 = currentValue;
                    dotCount++;
                    atLeastOneChar = false;
                    continue;
                }
                break;
            }
            if (!atLeastOneChar || current < end) return -1;
            switch (dotCount)
            {
                case 0:
                    return currentValue;
                case 1:
                    if (currentValue > 0xFFFFFF) return -1;
                    return (p0 << 24) | currentValue;
                case 2:
                    if (currentValue > 0xFFFF) return -1;
                    return (p0 << 24) | (p1 << 16) | currentValue;
                default:
                    p3 = currentValue;
                    if (p3 > 0xFF) return -1;
                    return (p0 << 24) | (p1 << 16) | (p2 << 8) | p3;
            }
        }

        /// <summary>.NET's IsValidCanonical: four decimal parts up to 255, a part not starting with 0 unless it is 0.</summary>
        static bool IPv4Strict(string name, int start, int end)
        {
            int dots = 0;
            long number = 0;
            bool haveNumber = false;
            bool firstCharIsZero = false;
            for (int i = start; i < end; i++)
            {
                char ch = name[i];
                if (IsDigit(ch))
                {
                    if (!haveNumber && ch == '0')
                    {
                        if (i + 1 < end && name[i + 1] == '0') return false;
                        firstCharIsZero = true;
                    }
                    haveNumber = true;
                    number = number * 10 + (ch - '0');
                    if (number > 255) return false;
                }
                else if (ch == '.')
                {
                    if (!haveNumber || (firstCharIsZero && number != 0)) return false;
                    dots++;
                    haveNumber = false;
                    number = 0;
                    firstCharIsZero = false;
                }
                else return false;
            }
            return dots == 3 && haveNumber;
        }

        /// <summary>
        /// The IPv6 address between start and end (inside the brackets) as .NET writes it, in brackets, or null when
        /// .NET's IPv6AddressHelper finds it invalid; its scope id (after '%', with the '%') and whether it is loopback.
        /// </summary>
        static string? IPv6Canonical(string s, int start, int end, out string scope, out bool loopback)
        {
            scope = "";
            loopback = false;
            int addressEnd = end;
            int percent = s.IndexOf('%', start, end - start);
            if (percent >= 0)
            {
                scope = s.Substring(percent, end - percent);
                addressEnd = percent;
            }
            int slash = s.IndexOf('/', start, addressEnd - start);
            if (slash >= 0)
            {
                // A prefix length of one or two digits after a number, which the address leaves out.
                int digits = addressEnd - slash - 1;
                if (digits < 1 || digits > 2 || slash == start || s[slash - 1] == ':') return null;
                for (int i = slash + 1; i < addressEnd; i++)
                    if (!IsDigit(s[i])) return null;
                addressEnd = slash;
            }
            var numbers = new int[8];
            if (!ParseIPv6(s, start, addressEnd, numbers)) return null;
            loopback = numbers[0] == 0 && numbers[1] == 0 && numbers[2] == 0 && numbers[3] == 0 && numbers[4] == 0
                && ((numbers[5] == 0 && numbers[6] == 0 && numbers[7] == 1)
                    || (numbers[6] == 0x7F00 && numbers[7] == 1 && (numbers[5] == 0 || numbers[5] == 0xFFFF)));

            // RFC 5952: the longest run of two or more zeros compressed, lowercase, IPv4 where .NET embeds it.
            int longest = 0, longestStart = -1, run = 0;
            for (int i = 0; i < 8; i++)
            {
                if (numbers[i] == 0)
                {
                    run++;
                    if (run > longest)
                    {
                        longest = run;
                        longestStart = i - run + 1;
                    }
                }
                else run = 0;
            }
            int rangeStart = -1, rangeEnd = 0;
            if (longest > 1)
            {
                rangeStart = longestStart;
                rangeEnd = longestStart + longest;
            }
            bool ipv4 = (numbers[0] == 0 && numbers[1] == 0 && numbers[2] == 0 && numbers[3] == 0 && numbers[6] != 0
                    && ((numbers[4] == 0 && (numbers[5] == 0 || numbers[5] == 0xFFFF)) || (numbers[4] == 0xFFFF && numbers[5] == 0)))
                || (numbers[4] == 0 && numbers[5] == 0x5EFE);
            var b = new StringBuilder();
            b.Append('[');
            for (int i = 0; i < 8; i++)
            {
                if (ipv4 && i == 6)
                {
                    b.Append(':');
                    b.Append((numbers[6] >> 8).ToString()).Append('.').Append((numbers[6] & 0xFF).ToString()).Append('.');
                    b.Append((numbers[7] >> 8).ToString()).Append('.').Append((numbers[7] & 0xFF).ToString());
                    break;
                }
                if (rangeStart == i) b.Append(':');
                if (rangeStart >= 0 && rangeStart <= i && rangeEnd == 8)
                {
                    b.Append(':');
                    break;
                }
                if (rangeStart >= 0 && rangeStart <= i && i < rangeEnd) continue;
                if (i != 0) b.Append(':');
                b.Append(numbers[i].ToString("x"));
            }
            b.Append(']');
            return b.ToString();
        }

        /// <summary>The eight 16-bit numbers of an IPv6 address without scope or prefix, by .NET's rules of validity.</summary>
        static bool ParseIPv6(string s, int start, int end, int[] numbers)
        {
            if (start >= end) return false;
            if (s[start] == ':' && (start + 1 >= end || s[start + 1] != ':')) return false;
            var groups = new int[8];
            int count = 0, compressAt = -1, i = start;
            bool expectingNumber = true;
            while (i < end)
            {
                if (s[i] == ':')
                {
                    if (i > start && s[i - 1] == ':')
                    {
                        if (compressAt >= 0) return false;
                        compressAt = count;
                        expectingNumber = false;
                    }
                    else expectingNumber = true;
                    i++;
                    continue;
                }
                int groupStart = i, value = 0;
                while (i < end && IsHex(s[i]) && i - groupStart < 5)
                {
                    value = value * 16 + HexValue(s[i]);
                    i++;
                }
                if (i < end && s[i] == '.')
                {
                    // An IPv4 address in the last 32 bits, strictly written.
                    if (count > 6 || !IPv4Strict(s, groupStart, end)) return false;
                    long v4 = 0, part = 0;
                    for (int k = groupStart; k < end; k++)
                    {
                        if (s[k] == '.')
                        {
                            v4 = (v4 << 8) | part;
                            part = 0;
                        }
                        else part = part * 10 + (s[k] - '0');
                    }
                    v4 = (v4 << 8) | part;
                    groups[count++] = (int)(v4 >> 16);
                    groups[count++] = (int)(v4 & 0xFFFF);
                    expectingNumber = false;
                    i = end;
                    break;
                }
                if (i == groupStart || i - groupStart > 4 || count == 8) return false;
                if (i < end && s[i] != ':') return false;
                groups[count++] = value;
                expectingNumber = false;
            }
            if (expectingNumber) return false;
            if (compressAt >= 0 ? count >= 8 : count != 8) return false;
            int fill = 8 - count;
            for (int k = 0, n = 0; k < 8; k++)
            {
                if (compressAt >= 0 && k >= compressAt && k < compressAt + fill) numbers[k] = 0;
                else numbers[k] = groups[n++];
            }
            return true;
        }

        /// <summary>The host as UriComponents.NormalizedHost gives it: a DNS name in Unicode, without a final dot.</summary>
        string NormalizedHost()
        {
            if (_hostKind != HostDns) return _host;
            string host = _host;
            if (_idnHost is null && host.IndexOf("xn--", StringComparison.OrdinalIgnoreCase) >= 0)
                host = IdnUnicode(host) ?? host;
            if (host.Length > 1 && host[host.Length - 1] == '.') host = host.Substring(0, host.Length - 1);
            return host;
        }

        static string? IdnAscii(string host) => Idna(host, true);

        static string? IdnUnicode(string host) => Idna(host, false);

        /// <summary>
        /// A host name to ASCII (punycode) or back by ICU's UTS 46, with the options .NET's IdnMapping gives ICU
        /// (nontransitional, CONTEXTJ checked), or null where ICU reports an error, as IdnMapping fails.
        /// </summary>
        static unsafe string? Idna(string host, bool toAscii)
        {
            const uint CheckContextJ = 0x8, NontransitionalToAscii = 0x10, NontransitionalToUnicode = 0x20;
            int status = 0;
            nint idna = NativeCore.Icu.uidna_openUTS46(CheckContextJ | (toAscii ? NontransitionalToAscii : NontransitionalToUnicode), &status);
            if (status > 0 || idna == 0) return null;
            var info = new byte[16];
            var dest = new char[host.Length * 4 + 64];
            int length;
            fixed (char* name = host)
            fixed (char* output = dest)
            fixed (byte* infoBytes = info)
            {
                infoBytes[0] = 16;
                length = toAscii
                    ? NativeCore.Icu.uidna_nameToASCII(idna, name, host.Length, output, dest.Length, infoBytes, &status)
                    : NativeCore.Icu.uidna_nameToUnicode(idna, name, host.Length, output, dest.Length, infoBytes, &status);
            }
            NativeCore.Icu.uidna_close(idna);
            uint errors = (uint)(info[4] | (info[5] << 8) | (info[6] << 16) | (info[7] << 24));
            if (status > 0 || errors != 0 || length <= 0) return null;
            return new string(dest, 0, length);
        }
    }
}
