using Netz.Starter;

namespace Netz.Tests;

public sealed class Crc32Tests {
  [Test(Description = "the check value of CRC-32/ISO-HDLC")]
  public void OfTheCheckInput() => Assert.That(Crc32.Of("123456789"u8.ToArray()), Is.EqualTo(0xCBF43926));
}
