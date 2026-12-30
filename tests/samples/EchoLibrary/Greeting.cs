using System;
using System.Globalization;
using System.Resources;

namespace EchoLibrary;

public static class Greeting {
  private static readonly ResourceManager _texts = new("EchoLibrary.Texts", typeof(Greeting).Assembly);

  public static string In(string culture) => _texts.GetString("Hello", CultureInfo.GetCultureInfo(culture));

  public static void Fail(string message) => throw new InvalidOperationException(message);
}
