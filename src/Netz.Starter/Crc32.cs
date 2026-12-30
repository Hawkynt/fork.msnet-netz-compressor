namespace Netz.Starter;

/// <summary>CRC-32 as in ISO-HDLC, zip and PNG: polynomial 0x04C11DB7, reflected.</summary>
internal static class Crc32 {
  private const uint _POLYNOMIAL = 0xEDB88320;

  public static uint Of(byte[] data, int offset = 0) {
    var table = new uint[256];
    for (var i = 0u; i < 256; ++i) {
      var value = i;
      for (var bit = 0; bit < 8; ++bit)
        value = (value & 1) == 0 ? value >> 1 : _POLYNOMIAL ^ (value >> 1);
      table[i] = value;
    }

    var result = uint.MaxValue;
    for (var i = offset; i < data.Length; ++i)
      result = table[(byte)(result ^ data[i])] ^ (result >> 8);
    return ~result;
  }
}
