// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


namespace System.Text.RegularExpressions
{
    using System.Diagnostics;
    using System.Diagnostics.CodeAnalysis;
    using static global::NativeCoreMemoryExtensions;

    /// <summary>Contains the code, written by <see cref="RegexWriter"/>, for <see cref="RegexInterpreter"/> to evaluate a regular expression.</summary>
    internal sealed class RegexInterpreterCode(RegexFindOptimizations findOptimizations, RegexOptions options, int[] codes, string[] strings, int trackcount)
    {
        /// <summary>Find logic to use to find the next possible location for a match.</summary>
        public readonly RegexFindOptimizations FindOptimizations = findOptimizations;
        /// <summary>The options associated with the regex.</summary>
        public readonly RegexOptions Options = options;
        /// <summary>RegexOpcodes and arguments written by <see cref="RegexWriter"/>.</summary>
        public readonly int[] Codes = codes;
        /// <summary>The string / set table. <see cref="Codes"/> includes offsets into this table, for string and set arguments.</summary>
        public readonly string[] Strings = strings;
        /// <summary>ASCII lookup table optimization for sets in <see cref="Strings"/>.</summary>
        public readonly uint[]?[] StringsAsciiLookup = new uint[strings.Length][];
        /// <summary>How many instructions in <see cref="Codes"/> use backtracking.</summary>
        public readonly int TrackCount = trackcount;

        /// <summary>Gets whether the specified opcode may incur backtracking.</summary>
        public static bool OpcodeBacktracks(RegexOpcode opcode)
        {
            opcode &= RegexOpcode.OperatorMask;
            return opcode is
                RegexOpcode.Oneloop or
                RegexOpcode.Onelazy or
                RegexOpcode.Notoneloop or
                RegexOpcode.Notonelazy or
                RegexOpcode.Setloop or
                RegexOpcode.Setlazy or
                RegexOpcode.Lazybranch or
                RegexOpcode.Branchmark or
                RegexOpcode.Lazybranchmark or
                RegexOpcode.Nullcount or
                RegexOpcode.Setcount or
                RegexOpcode.Branchcount or
                RegexOpcode.Lazybranchcount or
                RegexOpcode.Setmark or
                RegexOpcode.Capturemark or
                RegexOpcode.Getmark or
                RegexOpcode.Setjump or
                RegexOpcode.Backjump or
                RegexOpcode.Forejump or
                RegexOpcode.Goto;
        }

    }
}
