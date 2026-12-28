unit System.StdConvs;

{ Delphi's System.StdConvs (TO-DO-PAS "Native Pascal: System.UITypes and System.ConvUtils"): the standard families of
  System.ConvUtils, registered as the unit is initialized: distance (its common unit the meter), area (the square
  meter), volume (the cubic meter), mass (the gram), temperature (the degree Celsius) and time (the day, as a
  TDateTime counts), with their units' exact definitions: the SI's prefixes, the international inch, foot, yard, mile
  and pound (1959), the US gallon of 231 cubic inches and dry gallon of 268.8025, the imperial gallon of 4.54609
  liters, the IAU's astronomical unit, the Julian year's light-year and the Gregorian calendar's mean year (and its
  twelfth as a month). The temperatures and the Julian dates are offset scales, converted by routines. Written for
  Native Pascal from the units' definitions, not from Delphi's sources. }

interface

uses
  System.ConvUtils;

var
  cbDistance: TConvFamily;
  cbArea: TConvFamily;
  cbVolume: TConvFamily;
  cbMass: TConvFamily;
  cbTemperature: TConvFamily;
  cbTime: TConvFamily;

  { Distance }
  duMicromicrons, duAngstroms, duMillimicrons, duMicrons, duMillimeters, duCentimeters, duDecimeters, duMeters,
  duDecameters, duHectometers, duKilometers, duMegameters, duGigameters, duInches, duFeet, duYards, duMiles,
  duNauticalMiles, duAstronomicalUnits, duLightYears, duParsecs, duCubits, duFathoms, duFurlongs, duHands, duPaces,
  duRods, duChains, duLinks, duPicas, duPoints: TConvType;

  { Area }
  auSquareMillimeters, auSquareCentimeters, auSquareDecimeters, auSquareMeters, auSquareDecameters,
  auSquareHectometers, auSquareKilometers, auSquareInches, auSquareFeet, auSquareYards, auSquareMiles, auAcres,
  auCentares, auAres, auHectares, auSquareRods: TConvType;

  { Volume }
  vuCubicMillimeters, vuCubicCentimeters, vuCubicDecimeters, vuCubicMeters, vuCubicDecameters, vuCubicHectometers,
  vuCubicKilometers, vuCubicInches, vuCubicFeet, vuCubicYards, vuCubicMiles, vuMilliLiters, vuCentiLiters,
  vuDeciLiters, vuLiters, vuDecaLiters, vuHectoLiters, vuKiloLiters, vuAcreFeet, vuAcreInches, vuCords, vuCordFeet,
  vuDecisteres, vuSteres, vuDecasteres, vuFluidGallons, vuFluidQuarts, vuFluidPints, vuFluidCups, vuFluidGills,
  vuFluidOunces, vuFluidTablespoons, vuFluidTeaspoons, vuDryGallons, vuDryQuarts, vuDryPints, vuDryPecks,
  vuDryBuckets, vuDryBushels, vuUKGallons, vuUKPottle, vuUKQuarts, vuUKPints, vuUKGills, vuUKOunces, vuUKPecks,
  vuUKBuckets, vuUKBushels: TConvType;

  { Mass }
  muNanograms, muMicrograms, muMilligrams, muCentigrams, muDecigrams, muGrams, muDecagrams, muHectograms,
  muKilograms, muMetricTons, muDrams, muGrains, muLongTons, muTons, muOunces, muPounds, muStones: TConvType;

  { Temperature }
  tuCelsius, tuKelvin, tuFahrenheit, tuRankine, tuReaumur: TConvType;

  { Time }
  tuMilliSeconds, tuSeconds, tuMinutes, tuHours, tuDays, tuWeeks, tuFortnights, tuMonths, tuYears, tuDecades,
  tuCenturies, tuMillennia, tuDateTime, tuJulianDate, tuModifiedJulianDate: TConvType;

{ Temperatures between the scales: Celsius from and to Fahrenheit (32 at water's freezing, 212 at its boiling),
  Kelvin (the absolute scale of Celsius's degree), Rankine (that of Fahrenheit's) and Reaumur (80 at boiling). }
function FahrenheitToCelsius(const AValue: Double): Double;
function CelsiusToFahrenheit(const AValue: Double): Double;
function KelvinToCelsius(const AValue: Double): Double;
function CelsiusToKelvin(const AValue: Double): Double;
function RankineToCelsius(const AValue: Double): Double;
function CelsiusToRankine(const AValue: Double): Double;
function ReaumurToCelsius(const AValue: Double): Double;
function CelsiusToReaumur(const AValue: Double): Double;

{ A TDateTime as a Julian date (days since noon of 1 January 4713 BC, Julian calendar) and a modified Julian date
  (days since midnight of 17 November 1858), and back. }
function ConvDateTimeToJulianDate(const AValue: Double): Double;
function ConvJulianDateToDateTime(const AValue: Double): Double;
function ConvDateTimeToModifiedJulianDate(const AValue: Double): Double;
function ConvModifiedJulianDateToDateTime(const AValue: Double): Double;

implementation

const
  { TDateTime's day 0, 30 December 1899, as a Julian date and a modified Julian date. }
  JulianDateOfDay0 = 2415018.5;
  ModifiedJulianDateOfDay0 = 15018.0;

function FahrenheitToCelsius(const AValue: Double): Double;
begin
  Result := (AValue - 32) * 5 / 9;
end;

function CelsiusToFahrenheit(const AValue: Double): Double;
begin
  Result := AValue * 9 / 5 + 32;
end;

function KelvinToCelsius(const AValue: Double): Double;
begin
  Result := AValue - 273.15;
end;

function CelsiusToKelvin(const AValue: Double): Double;
begin
  Result := AValue + 273.15;
end;

function RankineToCelsius(const AValue: Double): Double;
begin
  Result := (AValue - 491.67) * 5 / 9;
end;

function CelsiusToRankine(const AValue: Double): Double;
begin
  Result := (AValue + 273.15) * 9 / 5;
end;

function ReaumurToCelsius(const AValue: Double): Double;
begin
  Result := AValue * 5 / 4;
end;

function CelsiusToReaumur(const AValue: Double): Double;
begin
  Result := AValue * 4 / 5;
end;

function ConvDateTimeToJulianDate(const AValue: Double): Double;
begin
  Result := AValue + JulianDateOfDay0;
end;

function ConvJulianDateToDateTime(const AValue: Double): Double;
begin
  Result := AValue - JulianDateOfDay0;
end;

function ConvDateTimeToModifiedJulianDate(const AValue: Double): Double;
begin
  Result := AValue + ModifiedJulianDateOfDay0;
end;

function ConvModifiedJulianDateToDateTime(const AValue: Double): Double;
begin
  Result := AValue - ModifiedJulianDateOfDay0;
end;

{ Celsius as itself, the common unit of temperatures. }
function Same(const AValue: Double): Double;
begin
  Result := AValue;
end;

initialization
  cbDistance := RegisterConversionFamily('Distance');
  cbArea := RegisterConversionFamily('Area');
  cbVolume := RegisterConversionFamily('Volume');
  cbMass := RegisterConversionFamily('Mass');
  cbTemperature := RegisterConversionFamily('Temperature');
  cbTime := RegisterConversionFamily('Time');
  duMicromicrons := RegisterConversionType(cbDistance, 'Micromicrons', 1E-12);
  duAngstroms := RegisterConversionType(cbDistance, 'Angstroms', 1E-10);
  duMillimicrons := RegisterConversionType(cbDistance, 'Millimicrons', 1E-9);
  duMicrons := RegisterConversionType(cbDistance, 'Microns', 1E-6);
  duMillimeters := RegisterConversionType(cbDistance, 'Millimeters', 0.001);
  duCentimeters := RegisterConversionType(cbDistance, 'Centimeters', 0.01);
  duDecimeters := RegisterConversionType(cbDistance, 'Decimeters', 0.1);
  duMeters := RegisterConversionType(cbDistance, 'Meters', 1);
  duDecameters := RegisterConversionType(cbDistance, 'Decameters', 10);
  duHectometers := RegisterConversionType(cbDistance, 'Hectometers', 100);
  duKilometers := RegisterConversionType(cbDistance, 'Kilometers', 1000);
  duMegameters := RegisterConversionType(cbDistance, 'Megameters', 1E6);
  duGigameters := RegisterConversionType(cbDistance, 'Gigameters', 1E9);
  duInches := RegisterConversionType(cbDistance, 'Inches', 0.0254);
  duFeet := RegisterConversionType(cbDistance, 'Feet', 0.3048);
  duYards := RegisterConversionType(cbDistance, 'Yards', 0.9144);
  duMiles := RegisterConversionType(cbDistance, 'Miles', 1609.344);
  duNauticalMiles := RegisterConversionType(cbDistance, 'NauticalMiles', 1852);
  duAstronomicalUnits := RegisterConversionType(cbDistance, 'AstronomicalUnits', 149597870700);
  duLightYears := RegisterConversionType(cbDistance, 'LightYears', 9460730472580800);
  duParsecs := RegisterConversionType(cbDistance, 'Parsecs', 149597870700 * 648000 / Pi);
  duCubits := RegisterConversionType(cbDistance, 'Cubits', 0.4572);
  duFathoms := RegisterConversionType(cbDistance, 'Fathoms', 1.8288);
  duFurlongs := RegisterConversionType(cbDistance, 'Furlongs', 201.168);
  duHands := RegisterConversionType(cbDistance, 'Hands', 0.1016);
  duPaces := RegisterConversionType(cbDistance, 'Paces', 0.762);
  duRods := RegisterConversionType(cbDistance, 'Rods', 5.0292);
  duChains := RegisterConversionType(cbDistance, 'Chains', 20.1168);
  duLinks := RegisterConversionType(cbDistance, 'Links', 0.201168);
  duPicas := RegisterConversionType(cbDistance, 'Picas', 0.0254 / 6);
  duPoints := RegisterConversionType(cbDistance, 'Points', 0.0254 / 72);
  auSquareMillimeters := RegisterConversionType(cbArea, 'SquareMillimeters', 1E-6);
  auSquareCentimeters := RegisterConversionType(cbArea, 'SquareCentimeters', 1E-4);
  auSquareDecimeters := RegisterConversionType(cbArea, 'SquareDecimeters', 0.01);
  auSquareMeters := RegisterConversionType(cbArea, 'SquareMeters', 1);
  auSquareDecameters := RegisterConversionType(cbArea, 'SquareDecameters', 100);
  auSquareHectometers := RegisterConversionType(cbArea, 'SquareHectometers', 1E4);
  auSquareKilometers := RegisterConversionType(cbArea, 'SquareKilometers', 1E6);
  auSquareInches := RegisterConversionType(cbArea, 'SquareInches', 0.00064516);
  auSquareFeet := RegisterConversionType(cbArea, 'SquareFeet', 0.09290304);
  auSquareYards := RegisterConversionType(cbArea, 'SquareYards', 0.83612736);
  auSquareMiles := RegisterConversionType(cbArea, 'SquareMiles', 2589988.110336);
  auAcres := RegisterConversionType(cbArea, 'Acres', 4046.8564224);
  auCentares := RegisterConversionType(cbArea, 'Centares', 1);
  auAres := RegisterConversionType(cbArea, 'Ares', 100);
  auHectares := RegisterConversionType(cbArea, 'Hectares', 1E4);
  auSquareRods := RegisterConversionType(cbArea, 'SquareRods', 25.29285264);
  vuCubicMillimeters := RegisterConversionType(cbVolume, 'CubicMillimeters', 1E-9);
  vuCubicCentimeters := RegisterConversionType(cbVolume, 'CubicCentimeters', 1E-6);
  vuCubicDecimeters := RegisterConversionType(cbVolume, 'CubicDecimeters', 0.001);
  vuCubicMeters := RegisterConversionType(cbVolume, 'CubicMeters', 1);
  vuCubicDecameters := RegisterConversionType(cbVolume, 'CubicDecameters', 1E3);
  vuCubicHectometers := RegisterConversionType(cbVolume, 'CubicHectometers', 1E6);
  vuCubicKilometers := RegisterConversionType(cbVolume, 'CubicKilometers', 1E9);
  vuCubicInches := RegisterConversionType(cbVolume, 'CubicInches', 1.6387064E-5);
  vuCubicFeet := RegisterConversionType(cbVolume, 'CubicFeet', 0.028316846592);
  vuCubicYards := RegisterConversionType(cbVolume, 'CubicYards', 0.764554857984);
  vuCubicMiles := RegisterConversionType(cbVolume, 'CubicMiles', 4168181825.440579584);
  vuMilliLiters := RegisterConversionType(cbVolume, 'MilliLiters', 1E-6);
  vuCentiLiters := RegisterConversionType(cbVolume, 'CentiLiters', 1E-5);
  vuDeciLiters := RegisterConversionType(cbVolume, 'DeciLiters', 1E-4);
  vuLiters := RegisterConversionType(cbVolume, 'Liters', 0.001);
  vuDecaLiters := RegisterConversionType(cbVolume, 'DecaLiters', 0.01);
  vuHectoLiters := RegisterConversionType(cbVolume, 'HectoLiters', 0.1);
  vuKiloLiters := RegisterConversionType(cbVolume, 'KiloLiters', 1);
  vuAcreFeet := RegisterConversionType(cbVolume, 'AcreFeet', 1233.48183754752);
  vuAcreInches := RegisterConversionType(cbVolume, 'AcreInches', 102.79015312896);
  vuCords := RegisterConversionType(cbVolume, 'Cords', 3.624556363776);
  vuCordFeet := RegisterConversionType(cbVolume, 'CordFeet', 0.453069545472);
  vuDecisteres := RegisterConversionType(cbVolume, 'Decisteres', 0.1);
  vuSteres := RegisterConversionType(cbVolume, 'Steres', 1);
  vuDecasteres := RegisterConversionType(cbVolume, 'Decasteres', 10);
  vuFluidGallons := RegisterConversionType(cbVolume, 'FluidGallons', 0.003785411784);
  vuFluidQuarts := RegisterConversionType(cbVolume, 'FluidQuarts', 0.003785411784 / 4);
  vuFluidPints := RegisterConversionType(cbVolume, 'FluidPints', 0.003785411784 / 8);
  vuFluidCups := RegisterConversionType(cbVolume, 'FluidCups', 0.003785411784 / 16);
  vuFluidGills := RegisterConversionType(cbVolume, 'FluidGills', 0.003785411784 / 32);
  vuFluidOunces := RegisterConversionType(cbVolume, 'FluidOunces', 0.003785411784 / 128);
  vuFluidTablespoons := RegisterConversionType(cbVolume, 'FluidTablespoons', 0.003785411784 / 256);
  vuFluidTeaspoons := RegisterConversionType(cbVolume, 'FluidTeaspoons', 0.003785411784 / 768);
  vuDryGallons := RegisterConversionType(cbVolume, 'DryGallons', 0.00440488377086);
  vuDryQuarts := RegisterConversionType(cbVolume, 'DryQuarts', 0.00440488377086 / 4);
  vuDryPints := RegisterConversionType(cbVolume, 'DryPints', 0.00440488377086 / 8);
  vuDryPecks := RegisterConversionType(cbVolume, 'DryPecks', 0.00440488377086 * 2);
  vuDryBuckets := RegisterConversionType(cbVolume, 'DryBuckets', 0.00440488377086 * 4);
  vuDryBushels := RegisterConversionType(cbVolume, 'DryBushels', 0.00440488377086 * 8);
  vuUKGallons := RegisterConversionType(cbVolume, 'UKGallons', 0.00454609);
  vuUKPottle := RegisterConversionType(cbVolume, 'UKPottle', 0.00454609 / 2);
  vuUKQuarts := RegisterConversionType(cbVolume, 'UKQuarts', 0.00454609 / 4);
  vuUKPints := RegisterConversionType(cbVolume, 'UKPints', 0.00454609 / 8);
  vuUKGills := RegisterConversionType(cbVolume, 'UKGills', 0.00454609 / 32);
  vuUKOunces := RegisterConversionType(cbVolume, 'UKOunces', 0.00454609 / 160);
  vuUKPecks := RegisterConversionType(cbVolume, 'UKPecks', 0.00454609 * 2);
  vuUKBuckets := RegisterConversionType(cbVolume, 'UKBuckets', 0.00454609 * 4);
  vuUKBushels := RegisterConversionType(cbVolume, 'UKBushels', 0.00454609 * 8);
  muNanograms := RegisterConversionType(cbMass, 'Nanograms', 1E-9);
  muMicrograms := RegisterConversionType(cbMass, 'Micrograms', 1E-6);
  muMilligrams := RegisterConversionType(cbMass, 'Milligrams', 0.001);
  muCentigrams := RegisterConversionType(cbMass, 'Centigrams', 0.01);
  muDecigrams := RegisterConversionType(cbMass, 'Decigrams', 0.1);
  muGrams := RegisterConversionType(cbMass, 'Grams', 1);
  muDecagrams := RegisterConversionType(cbMass, 'Decagrams', 10);
  muHectograms := RegisterConversionType(cbMass, 'Hectograms', 100);
  muKilograms := RegisterConversionType(cbMass, 'Kilograms', 1000);
  muMetricTons := RegisterConversionType(cbMass, 'MetricTons', 1E6);
  muDrams := RegisterConversionType(cbMass, 'Drams', 453.59237 / 256);
  muGrains := RegisterConversionType(cbMass, 'Grains', 0.06479891);
  muLongTons := RegisterConversionType(cbMass, 'LongTons', 453.59237 * 2240);
  muTons := RegisterConversionType(cbMass, 'Tons', 453.59237 * 2000);
  muOunces := RegisterConversionType(cbMass, 'Ounces', 453.59237 / 16);
  muPounds := RegisterConversionType(cbMass, 'Pounds', 453.59237);
  muStones := RegisterConversionType(cbMass, 'Stones', 453.59237 * 14);
  tuCelsius := RegisterConversionType(cbTemperature, 'Celsius', Same, Same);
  tuKelvin := RegisterConversionType(cbTemperature, 'Kelvin', KelvinToCelsius, CelsiusToKelvin);
  tuFahrenheit := RegisterConversionType(cbTemperature, 'Fahrenheit', FahrenheitToCelsius, CelsiusToFahrenheit);
  tuRankine := RegisterConversionType(cbTemperature, 'Rankine', RankineToCelsius, CelsiusToRankine);
  tuReaumur := RegisterConversionType(cbTemperature, 'Reaumur', ReaumurToCelsius, CelsiusToReaumur);
  tuMilliSeconds := RegisterConversionType(cbTime, 'MilliSeconds', 1 / 86400000);
  tuSeconds := RegisterConversionType(cbTime, 'Seconds', 1 / 86400);
  tuMinutes := RegisterConversionType(cbTime, 'Minutes', 1 / 1440);
  tuHours := RegisterConversionType(cbTime, 'Hours', 1 / 24);
  tuDays := RegisterConversionType(cbTime, 'Days', 1);
  tuWeeks := RegisterConversionType(cbTime, 'Weeks', 7);
  tuFortnights := RegisterConversionType(cbTime, 'Fortnights', 14);
  tuMonths := RegisterConversionType(cbTime, 'Months', 365.2425 / 12);
  tuYears := RegisterConversionType(cbTime, 'Years', 365.2425);
  tuDecades := RegisterConversionType(cbTime, 'Decades', 365.2425 * 10);
  tuCenturies := RegisterConversionType(cbTime, 'Centuries', 365.2425 * 100);
  tuMillennia := RegisterConversionType(cbTime, 'Millennia', 365.2425 * 1000);
  tuDateTime := RegisterConversionType(cbTime, 'DateTime', 1);
  tuJulianDate := RegisterConversionType(cbTime, 'JulianDate', ConvJulianDateToDateTime, ConvDateTimeToJulianDate);
  tuModifiedJulianDate := RegisterConversionType(cbTime, 'ModifiedJulianDate', ConvModifiedJulianDateToDateTime,
    ConvDateTimeToModifiedJulianDate);

end.
