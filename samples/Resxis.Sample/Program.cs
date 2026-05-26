using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Resxis.Sample;

var services = new ServiceCollection();
services.AddResxisLocalization();
var provider = services.BuildServiceProvider();
var loc = provider.GetRequiredService<IStringLocalizer<Strings>>();

CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en");
Console.WriteLine(loc["WELCOME"].Value);   // Welcome

CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("de");
Console.WriteLine(loc["WELCOME"].Value);   // Willkommen
