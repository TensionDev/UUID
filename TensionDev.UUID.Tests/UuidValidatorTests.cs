using System;
using Xunit;

namespace TensionDev.UUID.Tests
{
    public class UuidValidatorTests
    {
        [Fact]
        public void TestAllVariantByteValuesArePreservedAndMatched()
        {
            for (int variantByte = 0; variantByte <= byte.MaxValue; variantByte++)
            {
                string canonical = "00112233-4455-6677-" + variantByte.ToString("x2") + "99-aabbccddeeff";
                byte[] networkBytes = Convert.FromHexString("0011223344556677" + variantByte.ToString("x2") + "99AABBCCDDEEFF");
                byte[] mixedBytes = Convert.FromHexString("3322110055447766" + variantByte.ToString("x2") + "99AABBCCDDEEFF");
                byte[] originalNetwork = (byte[])networkBytes.Clone();
                byte[] originalMixed = (byte[])mixedBytes.Clone();

                Assert.Equal(UuidRepresentationMatch.BigEndian,
                    UuidValidator.MatchRepresentation(canonical, networkBytes).RepresentationMatch);
                Assert.Equal(UuidRepresentationMatch.BigEndian,
                    UuidValidator.MatchRepresentation(canonical, networkBytes.AsSpan()).RepresentationMatch);
                Assert.Equal(UuidRepresentationMatch.MixedEndian,
                    UuidValidator.MatchRepresentation(canonical, mixedBytes).RepresentationMatch);
                Assert.Equal(UuidRepresentationMatch.MixedEndian,
                    UuidValidator.MatchRepresentation(canonical, mixedBytes.AsSpan()).RepresentationMatch);
                Assert.Equal(originalNetwork, networkBytes);
                Assert.Equal(originalMixed, mixedBytes);

                Uuid uuid = new Uuid(networkBytes);
                Assert.Equal(canonical, uuid.ToString());
                Assert.Equal(networkBytes, uuid.ToByteArray());
                Guid guid = uuid.ToGuid();
                Assert.Equal(canonical, guid.ToString("D"));
                Assert.Equal(mixedBytes, guid.ToByteArray());
                Assert.Equal(networkBytes, Uuid.FromGuid(guid).ToByteArray());

                // Change only the leading variant bit: it must never be masked or normalised.
                networkBytes[8] ^= 0x80;
                mixedBytes[8] ^= 0x80;
                Assert.Equal(UuidRepresentationMatch.NoMatch,
                    UuidValidator.MatchRepresentation(canonical, networkBytes).RepresentationMatch);
                Assert.Equal(UuidRepresentationMatch.NoMatch,
                    UuidValidator.MatchRepresentation(canonical, networkBytes.AsSpan()).RepresentationMatch);
                Assert.Equal(UuidRepresentationMatch.NoMatch,
                    UuidValidator.MatchRepresentation(canonical, mixedBytes).RepresentationMatch);
                Assert.Equal(UuidRepresentationMatch.NoMatch,
                    UuidValidator.MatchRepresentation(canonical, mixedBytes.AsSpan()).RepresentationMatch);
            }
        }
        private const string Canonical = "00112233-4455-6677-8899-aabbccddeeff";
        private const string NetworkHex = "00112233445566778899AABBCCDDEEFF";
        private const string MixedHex = "33221100554477668899AABBCCDDEEFF";

        [Theory]
        [InlineData(Canonical, NetworkHex, UuidRepresentationMatch.BigEndian)]
        [InlineData(Canonical, MixedHex, UuidRepresentationMatch.MixedEndian)]
        [InlineData("00112233-4455-6677-8899-AABBCCDDEEFF", NetworkHex, UuidRepresentationMatch.BigEndian)]
        [InlineData("00112233-4455-6677-8899-aAbBcCdDeEfF", MixedHex, UuidRepresentationMatch.MixedEndian)]
        [InlineData("00000000-0000-0000-0000-000000000000", "00000000000000000000000000000000", UuidRepresentationMatch.Both)]
        [InlineData("ffffffff-ffff-ffff-ffff-ffffffffffff", "FFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFF", UuidRepresentationMatch.Both)]
        [InlineData("12343412-abab-cdcd-0123-456789abcdef", "12343412ABABCDCD0123456789ABCDEF", UuidRepresentationMatch.Both)]
        [InlineData(Canonical, "00112233445566778899AABBCCDDEE00", UuidRepresentationMatch.NoMatch)]
        [InlineData(Canonical, "00112233554466778899AABBCCDDEEFF", UuidRepresentationMatch.NoMatch)]
        [InlineData(Canonical, "FFEEDDCCBBAA99887766554433221100", UuidRepresentationMatch.NoMatch)]
        [InlineData("00112233-4455-f677-0899-aabbccddeeff", "001122334455F6770899AABBCCDDEEFF", UuidRepresentationMatch.BigEndian)]
        [InlineData("00112233-4455-0677-f899-aabbccddeeff", "3322110055447706F899AABBCCDDEEFF", UuidRepresentationMatch.MixedEndian)]
        public void TestRepresentationMatches(string canonical, string hex, UuidRepresentationMatch expected)
        {
            byte[] bytes = Convert.FromHexString(hex);
            byte[] original = (byte[])bytes.Clone();

            Assert.Equal(expected, UuidValidator.MatchRepresentation(canonical, bytes).RepresentationMatch);
            Assert.Equal(original, bytes);
            Assert.Equal(expected, UuidValidator.MatchRepresentation(canonical, bytes.AsSpan()).RepresentationMatch);
            Assert.Equal(original, bytes);
        }

        [Theory]
        [InlineData("")]
        [InlineData("00112233445566778899aabbccddeeff")]
        [InlineData("{00112233-4455-6677-8899-aabbccddeeff}")]
        [InlineData("(00112233-4455-6677-8899-aabbccddeeff)")]
        [InlineData(" 00112233-4455-6677-8899-aabbccddeeff")]
        [InlineData("00112233-4455-6677-8899-aabbccddeeff ")]
        [InlineData("00112233-4455-6677-8899-aabbccddeef\n")]
        [InlineData("00112233_4455-6677-8899-aabbccddeeff")]
        [InlineData("0011223-34455-6677-8899-aabbccddeeff")]
        [InlineData("g0112233-4455-6677-8899-aabbccddeeff")]
        [InlineData("00112233-4455-6677-8899-aabbccddeefg")]
        [InlineData("\uFF100112233-4455-6677-8899-aabbccddeeff")]
        [InlineData("00112233-4455-6677-8899-aabbccddeef\uFF46")]
        public void TestRejectsNonCanonicalStrings(string canonical)
        {
            byte[] bytes = Convert.FromHexString(NetworkHex);
            Assert.Throws<FormatException>(() => UuidValidator.MatchRepresentation(canonical, bytes));
            Assert.Throws<FormatException>(() => UuidValidator.MatchRepresentation(canonical, bytes.AsSpan()));
            Assert.Equal(Convert.FromHexString(NetworkHex), bytes);
        }

        [Fact]
        public void TestRejectsNullArguments()
        {
            byte[] bytes = new byte[16];
            Assert.Equal("canonicalString", Assert.Throws<ArgumentNullException>(() => UuidValidator.MatchRepresentation(null, bytes)).ParamName);
            Assert.Equal("canonicalString", Assert.Throws<ArgumentNullException>(() => UuidValidator.MatchRepresentation(null, bytes.AsSpan())).ParamName);
            Assert.Equal("binaryRepresentation", Assert.Throws<ArgumentNullException>(() => UuidValidator.MatchRepresentation(Canonical, (byte[])null)).ParamName);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(15)]
        [InlineData(17)]
        [InlineData(32)]
        public void TestRejectsInvalidBinaryLength(int length)
        {
            byte[] bytes = new byte[length];
            Assert.Equal("binaryRepresentation", Assert.Throws<ArgumentException>(() => UuidValidator.MatchRepresentation(Canonical, bytes)).ParamName);
            Assert.Equal("binaryRepresentation", Assert.Throws<ArgumentException>(() => UuidValidator.MatchRepresentation(Canonical, bytes.AsSpan())).ParamName);
        }

        [Fact]
        public void TestSpanSliceUsesOnlySuppliedBytes()
        {
            byte[] bytes = Convert.FromHexString("FF" + MixedHex + "FF");
            byte[] original = (byte[])bytes.Clone();
            Assert.Equal(UuidRepresentationMatch.MixedEndian,
                UuidValidator.MatchRepresentation(Canonical, bytes.AsSpan(1, 16)).RepresentationMatch);
            Assert.Equal(original, bytes);
            Assert.Throws<ArgumentException>(() => UuidValidator.MatchRepresentation(Canonical, default(ReadOnlySpan<byte>)));
        }
    }
}


