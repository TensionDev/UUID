// SPDX-License-Identifier: Apache-2.0
//
//   Copyright 2021 - 2026 TensionDev <TensionDev@outlook.com>
//
//   Licensed under the Apache License, Version 2.0 (the "License");
//   you may not use this file except in compliance with the License.
//   You may obtain a copy of the License at
//
//       http://www.apache.org/licenses/LICENSE-2.0
//
//   Unless required by applicable law or agreed to in writing, software
//   distributed under the License is distributed on an "AS IS" BASIS,
//   WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
//   See the License for the specific language governing permissions and
//   limitations under the License.


using System;

namespace TensionDev.UUID
{
    /// <summary>
    /// Matches canonical UUID strings against binary representations without interpreting version or variant bits.
    /// </summary>
    public static class UuidValidator
    {
        /// <summary>Determines which byte orderings match the canonical UUID string.</summary>
        /// <param name="canonicalString">A UUID in the 8-4-4-4-12 ASCII hexadecimal format.</param>
        /// <param name="binaryRepresentation">Exactly 16 bytes to compare without modification.</param>
        /// <returns>The matching byte ordering or orderings.</returns>
        /// <exception cref="ArgumentNullException">Either argument is null.</exception>
        /// <exception cref="FormatException">The string is not in canonical format.</exception>
        /// <exception cref="ArgumentException">The binary representation is not 16 bytes long.</exception>
        public static UuidValidationResult MatchRepresentation(string canonicalString, byte[] binaryRepresentation)
        {
            if (canonicalString == null)
                throw new ArgumentNullException(nameof(canonicalString));
            if (binaryRepresentation == null)
                throw new ArgumentNullException(nameof(binaryRepresentation));

            return MatchCore(canonicalString, binaryRepresentation);
        }

#if NETCOREAPP2_1_OR_GREATER
        /// <summary>Determines which byte orderings match the canonical UUID string.</summary>
        /// <param name="canonicalString">A UUID in the 8-4-4-4-12 ASCII hexadecimal format.</param>
        /// <param name="binaryRepresentation">Exactly 16 bytes to compare without modification.</param>
        /// <returns>The matching byte ordering or orderings.</returns>
        /// <exception cref="ArgumentNullException">The canonical string is null.</exception>
        /// <exception cref="FormatException">The string is not in canonical format.</exception>
        /// <exception cref="ArgumentException">The binary representation is not 16 bytes long.</exception>
        public static UuidValidationResult MatchRepresentation(string canonicalString, ReadOnlySpan<byte> binaryRepresentation)
        {
            if (canonicalString == null)
                throw new ArgumentNullException(nameof(canonicalString));

            return MatchCore(canonicalString, binaryRepresentation);
        }
#endif

        private static UuidValidationResult MatchCore(string canonicalString,
#if NETCOREAPP2_1_OR_GREATER
            ReadOnlySpan<byte> binaryRepresentation)
#else
            byte[] binaryRepresentation)
#endif
        {
            if (canonicalString.Length != 36)
                throw new FormatException("The canonical UUID string has an invalid format.");

            byte[] canonicalBytes = new byte[16];
            int byteIndex = 0;
            for (int i = 0; i < canonicalString.Length;)
            {
                if (i == 8 || i == 13 || i == 18 || i == 23)
                {
                    if (canonicalString[i++] != '-')
                        throw new FormatException("The canonical UUID string has an invalid format.");
                    continue;
                }

                int high = HexValue(canonicalString[i++]);
                int low = HexValue(canonicalString[i++]);
                if (high < 0 || low < 0)
                    throw new FormatException("The canonical UUID string has an invalid format.");
                canonicalBytes[byteIndex++] = (byte)((high << 4) | low);
            }

            if (binaryRepresentation.Length != 16)
                throw new ArgumentException("The binary representation is not 16 bytes long.", nameof(binaryRepresentation));

            bool bigEndian = true;
            bool mixedEndian = true;
            for (int i = 0; i < 16; i++)
            {
                int mixedIndex = i < 4 ? 3 - i : i < 6 ? 9 - i : i < 8 ? 13 - i : i;
                bigEndian &= binaryRepresentation[i] == canonicalBytes[i];
                mixedEndian &= binaryRepresentation[i] == canonicalBytes[mixedIndex];
            }

            return new UuidValidationResult(bigEndian
                ? (mixedEndian ? UuidRepresentationMatch.Both : UuidRepresentationMatch.BigEndian)
                : (mixedEndian ? UuidRepresentationMatch.MixedEndian : UuidRepresentationMatch.NoMatch));
        }

        private static int HexValue(char value)
        {
            if (value >= '0' && value <= '9') return value - '0';
            if (value >= 'a' && value <= 'f') return value - 'a' + 10;
            if (value >= 'A' && value <= 'F') return value - 'A' + 10;
            return -1;
        }
    }
}

