// .NET's AssemblyName natively (TO-DO "M6: Binder: Types II"): C# keeps binding .NET's AssemblyName, which
// System.Reflection.Metadata makes of its definitions and references and Roslyn reads, and natively its values are
// objects of NativeAssemblyName, which stands in for it (NativeCore.StandInName), as NativeVersion does for Version.
// Its members are the core's by the usual convention (StaticAssemblyNameMembers, AssemblyNameMembers): a name, a
// version, a culture's name (cultures beyond the invariant one are not native, so the name is kept as given), a
// public key or its token (the token computed from the key as .NET computes it), the flags, the content type and
// the processor architecture packed in them as .NET packs them, and the display name as .NET writes it
// (AssemblyNameFormatter). Parsing a display name and the code base are extern. Assembly.GetName gives the program's
// identity, read from its display name (Intrinsics.AssemblyOf).
#nullable enable

namespace NativeCore
{
    using System;
    using System.Reflection;
    using System.Text;
    sealed class NativeAssemblyName : System.ICloneable
    {
        /// <summary>ICloneable's Clone, as .NET's AssemblyName's (TO-DO "Native C#: Arrays' Last Gaps").</summary>
        object System.ICloneable.Clone() => AssemblyNameMembers.Clone(Of(this));

        internal string? Name;
        internal System.Version? Version;
        internal string? CultureName;
        internal byte[]? PublicKey;
        internal byte[]? PublicKeyToken;
        internal AssemblyNameFlags Flags;
        internal System.Configuration.Assemblies.AssemblyHashAlgorithm HashAlgorithm;
        internal System.Configuration.Assemblies.AssemblyVersionCompatibility VersionCompatibility = System.Configuration.Assemblies.AssemblyVersionCompatibility.SameMachine;

        /// <summary>The stand-in as the .NET type C# sees, and back.</summary>
        internal static System.Reflection.AssemblyName Of(NativeAssemblyName name) => (System.Reflection.AssemblyName)(object)name;

        internal static NativeAssemblyName Of(System.Reflection.AssemblyName name) => (NativeAssemblyName)(object)name;

        /// <summary>The public key's token: the last 8 bytes of its SHA-1 hash, reversed, as .NET computes it; empty for an empty key.</summary>
        internal byte[]? Token()
        {
            if (PublicKeyToken != null || PublicKey == null) return PublicKeyToken;
            if (PublicKey.Length == 0) return PublicKeyToken = new byte[0];
            var engine = new Sha1Engine();
            engine.Append(PublicKey, 0, PublicKey.Length);
            var hash = engine.Finish();
            Object.Free(engine);
            var token = new byte[8];
            for (int i = 0; i < 8; i++) token[i] = hash[hash.Length - 1 - i];
            return PublicKeyToken = token;
        }

        /// <summary>The display name, as .NET's AssemblyNameFormatter writes it; empty without a name.</summary>
        internal string FullName
        {
            get
            {
                if (string.IsNullOrEmpty(Name)) return string.Empty;
                var text = new StringBuilder();
                AppendQuoted(text, Name);
                if (Version != null)
                {
                    ushort major = (ushort)Version.Major;
                    if (major != ushort.MaxValue)
                    {
                        text.Append(", Version=").Append(major);
                        ushort minor = (ushort)Version.Minor;
                        if (minor != ushort.MaxValue)
                        {
                            text.Append('.').Append(minor);
                            ushort build = (ushort)Version.Build;
                            if (build != ushort.MaxValue)
                            {
                                text.Append('.').Append(build);
                                ushort revision = (ushort)Version.Revision;
                                if (revision != ushort.MaxValue) text.Append('.').Append(revision);
                            }
                        }
                    }
                }
                if (CultureName != null)
                {
                    text.Append(", Culture=");
                    AppendQuoted(text, CultureName.Length == 0 ? "neutral" : CultureName);
                }
                var token = Token();
                var keyOrToken = token ?? PublicKey;
                if (keyOrToken != null)
                {
                    if (token != null && token.Length > 8) throw new ArgumentException("Value does not fall within the expected range.");
                    text.Append(token != null ? ", PublicKeyToken=" : ", PublicKey=");
                    if (keyOrToken.Length == 0) text.Append("null");
                    else
                        foreach (var b in keyOrToken) text.Append("0123456789abcdef"[b >> 4]).Append("0123456789abcdef"[b & 0xF]);
                }
                if ((Flags & AssemblyNameFlags.Retargetable) != 0) text.Append(", Retargetable=Yes");
                if (ContentType == AssemblyContentType.WindowsRuntime) text.Append(", ContentType=WindowsRuntime");
                var name = text.ToString();
                Object.Free(text);
                return name;
            }
        }

        /// <summary>A part of a display name, quoted where it has white space around it or quotes, its special chars escaped.</summary>
        static void AppendQuoted(StringBuilder text, string s)
        {
            bool quoted = s.Length != s.Trim().Length || s.IndexOf('"') >= 0 || s.IndexOf('\'') >= 0;
            if (quoted) text.Append('"');
            foreach (var c in s)
            {
                switch (c)
                {
                    case '\\': case ',': case '=': case '\'': case '"': text.Append('\\'); break;
                    case '\t': text.Append("\\t"); continue;
                    case '\r': text.Append("\\r"); continue;
                    case '\n': text.Append("\\n"); continue;
                }
                text.Append(c);
            }
            if (quoted) text.Append('"');
        }

        internal AssemblyContentType ContentType
        {
            get
            {
                int x = ((int)Flags & 0x00000E00) >> 9;
                return x < 0 || x > 1 ? AssemblyContentType.Default : (AssemblyContentType)x;
            }
            set
            {
                int x = (int)value;
                if (x < 0 || x > 1) x = 0;
                Flags = (AssemblyNameFlags)((int)Flags & unchecked((int)0xFFFFF1FF)) | (AssemblyNameFlags)(x << 9);
            }
        }

        public override string ToString() => FullName;

        /// <summary>
        /// The parts of a display name as Roslyn writes the program's (Intrinsics.AssemblyOf): the name, its escapes and
        /// quotes undone, then Version, Culture (neutral being the invariant culture's empty name) and PublicKeyToken or
        /// PublicKey (null being empty) after commas.
        /// </summary>
        internal static NativeAssemblyName FromDisplayName(string displayName)
        {
            var result = new NativeAssemblyName();
            var name = new StringBuilder();
            int i = 0;
            char quote = i < displayName.Length && displayName[i] is '"' or '\'' ? displayName[i++] : '\0';
            for (; i < displayName.Length; i++)
            {
                char c = displayName[i];
                if (quote != '\0' && c == quote) { i++; break; }
                if (quote == '\0' && c == ',') break;
                if (c == '\\' && i + 1 < displayName.Length)
                {
                    c = displayName[++i];
                    name.Append(c == 't' ? '\t' : c == 'r' ? '\r' : c == 'n' ? '\n' : c);
                }
                else name.Append(c);
            }
            result.Name = name.ToString();
            Object.Free(name);
            foreach (var part in displayName.Substring(Math.Min(i, displayName.Length)).Split(','))
            {
                int equals = part.IndexOf('=');
                if (equals < 0) continue;
                var key = part.Substring(0, equals).Trim();
                var value = part.Substring(equals + 1).Trim();
                if (key == "Version") result.Version = ParseVersion(value);
                else if (key == "Culture") result.CultureName = value == "neutral" ? "" : value;
                else if (key == "PublicKeyToken") result.PublicKeyToken = Hex(value);
                else if (key == "PublicKey") result.PublicKey = Hex(value);
            }
            return result;
        }

        static System.Version ParseVersion(string text)
        {
            var parts = text.Split('.');
            int Part(int index) => index < parts.Length ? int.Parse(parts[index]) : -1;
            return parts.Length >= 4 ? new System.Version(Part(0), Part(1), Part(2), Part(3))
                : parts.Length == 3 ? new System.Version(Part(0), Part(1), Part(2)) : new System.Version(Part(0), Part(1));
        }

        static byte[] Hex(string text)
        {
            if (text == "null") return new byte[0];
            var bytes = new byte[text.Length / 2];
            for (int i = 0; i < bytes.Length; i++) bytes[i] = (byte)Convert.ToInt32(text.Substring(2 * i, 2), 16);
            return bytes;
        }
    }

    static class StaticAssemblyNameMembers
    {
        public static System.Reflection.AssemblyName New() => NativeAssemblyName.Of(new NativeAssemblyName());

        public static extern System.Reflection.AssemblyName New(string assemblyName);

        /// <summary>.NET's: the simple names compared ignoring case.</summary>
        public static bool ReferenceMatchesDefinition(System.Reflection.AssemblyName? reference, System.Reflection.AssemblyName? definition)
        {
            if ((object?)reference == (object?)definition) return true;
            if (reference == null) throw new ArgumentNullException(nameof(reference));
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            return string.Equals(NativeAssemblyName.Of(reference).Name ?? string.Empty, NativeAssemblyName.Of(definition).Name ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        }

        public static extern System.Reflection.AssemblyName GetAssemblyName(string assemblyFile);
    }

    /// <summary>AssemblyName's instance members; ToString is NativeAssemblyName's override.</summary>
    static class AssemblyNameMembers
    {
        public static string? get_Name(this System.Reflection.AssemblyName name) => NativeAssemblyName.Of(name).Name;

        public static void set_Name(this System.Reflection.AssemblyName name, string? value) => NativeAssemblyName.Of(name).Name = value;

        public static System.Version? get_Version(this System.Reflection.AssemblyName name) => NativeAssemblyName.Of(name).Version;

        public static void set_Version(this System.Reflection.AssemblyName name, System.Version? value) => NativeAssemblyName.Of(name).Version = value;

        public static string? get_CultureName(this System.Reflection.AssemblyName name) => NativeAssemblyName.Of(name).CultureName;

        public static void set_CultureName(this System.Reflection.AssemblyName name, string? value) => NativeAssemblyName.Of(name).CultureName = value;

        public static extern System.Globalization.CultureInfo? get_CultureInfo(this System.Reflection.AssemblyName name);

        public static extern void set_CultureInfo(this System.Reflection.AssemblyName name, System.Globalization.CultureInfo? value);

        /// <summary>The flags without the content type and processor architecture, which .NET packs in them too.</summary>
        public static AssemblyNameFlags get_Flags(this System.Reflection.AssemblyName name) =>
            (AssemblyNameFlags)((uint)NativeAssemblyName.Of(name).Flags & 0xFFFFF10F);

        public static void set_Flags(this System.Reflection.AssemblyName name, AssemblyNameFlags value)
        {
            var native = NativeAssemblyName.Of(name);
            native.Flags = (AssemblyNameFlags)((uint)native.Flags & 0x00000EF0) | (AssemblyNameFlags)((uint)value & 0xFFFFF10F);
        }

        public static AssemblyContentType get_ContentType(this System.Reflection.AssemblyName name) => NativeAssemblyName.Of(name).ContentType;

        public static void set_ContentType(this System.Reflection.AssemblyName name, AssemblyContentType value) => NativeAssemblyName.Of(name).ContentType = value;

        public static ProcessorArchitecture get_ProcessorArchitecture(this System.Reflection.AssemblyName name)
        {
            int x = ((int)NativeAssemblyName.Of(name).Flags & 0x70) >> 4;
            return x > 5 ? ProcessorArchitecture.None : (ProcessorArchitecture)x;
        }

        public static void set_ProcessorArchitecture(this System.Reflection.AssemblyName name, ProcessorArchitecture value)
        {
            int x = (int)value & 0x07;
            if (x > 5) return;
            var native = NativeAssemblyName.Of(name);
            native.Flags = (AssemblyNameFlags)((int)native.Flags & unchecked((int)0xFFFFFF0F)) | (AssemblyNameFlags)(x << 4);
        }

        public static System.Configuration.Assemblies.AssemblyHashAlgorithm get_HashAlgorithm(this System.Reflection.AssemblyName name) => NativeAssemblyName.Of(name).HashAlgorithm;

        public static void set_HashAlgorithm(this System.Reflection.AssemblyName name, System.Configuration.Assemblies.AssemblyHashAlgorithm value) => NativeAssemblyName.Of(name).HashAlgorithm = value;

        public static System.Configuration.Assemblies.AssemblyVersionCompatibility get_VersionCompatibility(this System.Reflection.AssemblyName name) => NativeAssemblyName.Of(name).VersionCompatibility;

        public static void set_VersionCompatibility(this System.Reflection.AssemblyName name, System.Configuration.Assemblies.AssemblyVersionCompatibility value) =>
            NativeAssemblyName.Of(name).VersionCompatibility = value;

        public static byte[]? GetPublicKey(this System.Reflection.AssemblyName name) => NativeAssemblyName.Of(name).PublicKey;

        /// <summary>The key, and the flag that says the name has one.</summary>
        public static void SetPublicKey(this System.Reflection.AssemblyName name, byte[]? publicKey)
        {
            var native = NativeAssemblyName.Of(name);
            native.PublicKey = publicKey;
            native.Flags = publicKey == null ? native.Flags & ~AssemblyNameFlags.PublicKey : native.Flags | AssemblyNameFlags.PublicKey;
        }

        public static byte[]? GetPublicKeyToken(this System.Reflection.AssemblyName name) => NativeAssemblyName.Of(name).Token();

        public static void SetPublicKeyToken(this System.Reflection.AssemblyName name, byte[]? publicKeyToken) => NativeAssemblyName.Of(name).PublicKeyToken = publicKeyToken;

        public static string get_FullName(this System.Reflection.AssemblyName name) => NativeAssemblyName.Of(name).FullName;

        public static extern string? get_CodeBase(this System.Reflection.AssemblyName name);

        public static extern void set_CodeBase(this System.Reflection.AssemblyName name, string? value);

        /// <summary>A copy of the name's parts, the keys' arrays copied too.</summary>
        public static object Clone(this System.Reflection.AssemblyName name)
        {
            var native = NativeAssemblyName.Of(name);
            var copy = new NativeAssemblyName
            {
                Name = native.Name,
                Version = native.Version,
                CultureName = native.CultureName,
                PublicKey = native.PublicKey == null ? null : (byte[])native.PublicKey.Clone(),
                PublicKeyToken = native.PublicKeyToken == null ? null : (byte[])native.PublicKeyToken.Clone(),
                Flags = native.Flags,
                HashAlgorithm = native.HashAlgorithm,
                VersionCompatibility = native.VersionCompatibility,
            };
            return NativeAssemblyName.Of(copy);
        }
    }
}
