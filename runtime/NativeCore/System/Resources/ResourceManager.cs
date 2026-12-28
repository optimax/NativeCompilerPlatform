// The native core's ResourceManager (TO-DO "M3: Resources and Encodings", the user's answer (a)): the strings of the
// module's resource sets, which the driver read from the program's .resx files and the frontend compiled into the
// program (the ResourceString intrinsic), found by the base name and the string's name. One culture, the invariant
// one: the culture asked for changes nothing. Resources of other kinds (streams, images) are not here.
#nullable enable

namespace System.Resources
{
    using System.Globalization;
    /// <summary>A resource set not found (TO-DO "M6: Binder: SRM's Core Members"): what Common's SR of dotnet/runtime's libraries catches.</summary>
    public class MissingManifestResourceException : SystemException
    {
        private protected override int NativeHResult => unchecked((int)0x80131532);
        public MissingManifestResourceException() : base("Unable to find manifest resource.") { }
        public MissingManifestResourceException(string? message) : base(message) { }
        public MissingManifestResourceException(string? message, Exception? inner) : base(message, inner) { }
    }

    public class ResourceManager
    {
        readonly string _baseName;

        /// <summary>The resources of a type's resource set, whose base name is the type's full name (as the generated resource classes pass it).</summary>
        public ResourceManager(Type resourceSource)
        {
            if (resourceSource == null) throw new ArgumentNullException(nameof(resourceSource));
            _baseName = resourceSource.FullName!;
        }

        /// <summary>
        /// The resources of a base name. The assembly (.NET's parameter is an Assembly, which the core has not) is not
        /// asked, since a module's resources are all compiled into it.
        /// </summary>
        public ResourceManager(string baseName, object? assembly)
        {
            if (baseName == null) throw new ArgumentNullException(nameof(baseName));
            _baseName = baseName;
        }

        public virtual string BaseName => _baseName;

        /// <summary>The string of the name in the resource set; null when it has none.</summary>
        public virtual string? GetString(string name)
        {
            if (name == null) throw new ArgumentNullException(nameof(name));
            return NativeCore.Intrinsics.ResourceString(_baseName, name);
        }

        public virtual string? GetString(string name, CultureInfo? culture) => GetString(name);
    }
}
