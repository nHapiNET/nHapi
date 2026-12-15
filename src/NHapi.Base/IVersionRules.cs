/*
  This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
  If a copy of the MPL was not distributed with this file, You can obtain one at
  https://mozilla.org/MPL/2.0/.
*/

namespace NHapi.Base
{
    /// <summary>
    /// The version-dependent rules that parsing and encoding follow for one HL7 version.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Every member is plain data (a flag, a character, a number or a list), never code, so a
    /// version's rules can later be supplied by its model package or by a JSON file that describes
    /// a custom version. <see cref="VersionRulesRegistry"/> resolves the rules for a version, and
    /// <see cref="VersionRules"/> is a ready-made implementation.
    /// </para>
    /// <para>
    /// These are encoding and model rules, not a conformance profile. They say what a version of
    /// the standard allows, not what a particular interface constrains.
    /// </para>
    /// </remarks>
    public interface IVersionRules
    {
        /// <summary>
        /// Gets the version these rules describe, or <see langword="null"/> for the fallback rules
        /// used when a version is missing or isn't a valid version string.
        /// </summary>
        Hl7Version Version { get; }

        /// <summary>
        /// Gets the largest number of characters MSH-2 (encoding characters) may hold: 4 when it
        /// holds only the component, repetition, escape and subcomponent characters, or 5 when it
        /// may also hold a truncation character.
        /// </summary>
        int MaximumEncodingCharactersLength { get; }

        /// <summary>
        /// Gets a value indicating whether a truncation character declared as the fifth MSH-2
        /// character is honoured. When <see langword="false"/>, a fifth character is ignored and
        /// the version has no truncation character.
        /// </summary>
        bool HonoursDeclaredTruncationCharacter { get; }

        /// <summary>
        /// Gets a value indicating whether a truncation character is always in use, so that
        /// <see cref="DefaultTruncationCharacter"/> applies when MSH-2 doesn't declare one. When
        /// <see langword="false"/>, a truncation character is in use only if MSH-2 declares it.
        /// </summary>
        bool TruncationCharacterAlwaysInUse { get; }

        /// <summary>
        /// Gets the truncation character the version names as its default, or
        /// <see langword="null"/> if the version has no truncation character. Whether nHapi
        /// applies it when MSH-2 doesn't declare one is decided by
        /// <see cref="TruncationCharacterAlwaysInUse"/>.
        /// </summary>
        char? DefaultTruncationCharacter { get; }

        /// <summary>
        /// Gets a value indicating whether the version's model has the DTM (date/time) data type.
        /// When <see langword="false"/>, an OBX-2 value of "DTM" is read as "DT".
        /// </summary>
        bool HasDtmDataType { get; }
    }
}