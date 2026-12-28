program Conversions;
{ System.ConvUtils and System.StdConvs (TO-DO-PAS "Native Pascal: System.UITypes and System.ConvUtils"): the six
  standard families, each unit's amount of its family's common unit (from its exact definition), conversions between
  every two units of a family there and back, the temperatures' offset scales, Julian dates, ratios, sums, differences
  and comparisons; descriptions, families and units found by them; values as text and back; a family of the
  program's own, registered and unregistered, and the refusals: units of two families, a description used twice, a
  factor of zero, text that is no value. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Math, System.ConvUtils, System.StdConvs;

procedure Families;
var
  All: TConvFamilyArray;
  Units: TConvTypeArray;
  F, U, A, B, Pairs, Bad: Integer;
  Value: Double;
begin
  GetConvFamilies(All);
  WriteLn('families: ', Length(All));
  for F := 0 to High(All) do
  begin
    GetConvTypes(All[F], Units);
    WriteLn(ConvFamilyToDescription(All[F]), ': ', Length(Units), ' units');
    for U := 0 to High(Units) do
      if All[F] <> cbTemperature then
        WriteLn('  ', ConvTypeToDescription(Units[U]), ' ', Format('%.12g', [ConvertFrom(Units[U], 1)]));
    Pairs := 0;
    Bad := 0;
    for A := 0 to High(Units) do
      for B := 0 to High(Units) do
      begin
        // Not through a Julian date, whose 2.4 million days keep a day to 4E-10 of it, a millisecond to 0.04 (Times
        // converts them), and within a millionth: a Julian date's value through another unit keeps that many digits.
        if (Units[B] = tuJulianDate) or (Units[B] = tuModifiedJulianDate) then
          Continue;
        Value := Convert(Convert(37.5, Units[A], Units[B]), Units[B], Units[A]);
        Inc(Pairs);
        if not SameValue(Value, 37.5, 1E-6) then
          Inc(Bad);
      end;
    WriteLn('  there and back: ', Pairs, ' pairs, ', Bad, ' off');
  end;
end;

procedure Temperatures;
const
  Points: array[0..2] of Double = (-40, 0, 100);
var
  I: Integer;
begin
  for I := 0 to 2 do
    WriteLn(Format('%g C: %g F, %g K, %g R, %g Re', [Points[I], Convert(Points[I], tuCelsius, tuFahrenheit),
      Convert(Points[I], tuCelsius, tuKelvin), Convert(Points[I], tuCelsius, tuRankine), Convert(Points[I], tuCelsius, tuReaumur)]));
  WriteLn(Format('98.6 F: %.4g C, 0 K: %g F, 0 R: %g K; routines %g %g', [Convert(98.6, tuFahrenheit, tuCelsius),
    Convert(0, tuKelvin, tuFahrenheit), Convert(0, tuRankine, tuKelvin), FahrenheitToCelsius(212), CelsiusToReaumur(100)]));
end;

procedure Times;
begin
  WriteLn(Format('a week %g hours, a year %g days, a month %g days, a century %g years, a day %g ms', [Convert(1, tuWeeks, tuHours),
    Convert(1, tuYears, tuDays), Convert(1, tuMonths, tuDays), Convert(1, tuCenturies, tuYears), Convert(1, tuDays, tuMilliSeconds)]));
  WriteLn(Format('day 0: Julian %g, modified %g; 2000-01-01 12:00: Julian %g; Julian 2451545 as a date %s', [
    Convert(0, tuDateTime, tuJulianDate), Convert(0, tuDateTime, tuModifiedJulianDate),
    Convert(EncodeDate(2000, 1, 1) + 0.5, tuDateTime, tuJulianDate),
    FormatDateTime('yyyy-mm-dd hh:nn', Convert(2451545, tuJulianDate, tuDateTime))]));
end;

procedure Arithmetic;
begin
  WriteLn(Format('60 mph: %.6g km/h, %.6g m/s; 1 l/100km: %.6g miles per US gallon', [Convert(60, duMiles, tuHours, duKilometers, tuHours),
    Convert(60, duMiles, tuHours, duMeters, tuSeconds), 100 / Convert(1, vuLiters, duKilometers, vuFluidGallons, duMiles)]));
  WriteLn(Format('1 ft + 6 in = %g in, 1 yd - 1 ft = %g ft, 1 m + 1 ft = %.6g cm', [ConvAdd(1, duFeet, 6, duInches, duInches),
    ConvDiff(1, duYards, 1, duFeet, duFeet), ConvAdd(1, duMeters, 1, duFeet, duCentimeters)]));
  WriteLn('compared: ', ConvCompareValue(1, duFeet, 12, duInches), ' ', ConvCompareValue(1, duMeters, 1, duYards), ' ',
    ConvCompareValue(1, muKilograms, 2.2, muPounds), ', the same: ', ConvSameValue(1, duYards, 3, duFeet), ' ',
    ConvSameValue(1, vuLiters, 1, vuCubicDecimeters), ' ', ConvSameValue(1, vuUKGallons, 1, vuFluidGallons));
  WriteLn(Format('1 acre %.6g sq m, 1 sq mi %g acres, 1 cubic ft %.6g l, 1 stone %g lb, 1 nautical mile %.6g mi, 1 pica %g pt',
    [Convert(1, auAcres, auSquareMeters), Convert(1, auSquareMiles, auAcres), Convert(1, vuCubicFeet, vuLiters),
    Convert(1, muStones, muPounds), Convert(1, duNauticalMiles, duMiles), Convert(1, duPicas, duPoints)]));
end;

procedure Descriptions;
var
  T: TConvType;
  F: TConvFamily;
  Value: Double;
begin
  WriteLn('found: ', DescriptionToConvType('meters', T), ' ', T = duMeters, ' ', DescriptionToConvType(cbMass, 'POUNDS', T), ' ',
    T = muPounds, ' ', DescriptionToConvType(cbMass, 'Meters', T), ' ', T = CIllegalConvType, ' ',
    DescriptionToConvFamily('temperature', F), ' ', F = cbTemperature, ' ', DescriptionToConvType('Furlongs per fortnight', T));
  WriteLn('families of: ', ConvFamilyToDescription(ConvTypeToFamily(vuLiters)), ' ', ConvTypeToFamily(CIllegalConvType),
    ' ', CompatibleConversionType(tuKelvin, cbTemperature), ' ', CompatibleConversionType(tuSeconds, cbTemperature), ' ',
    CompatibleConversionTypes(duFeet, duMiles), ' ', CompatibleConversionTypes(duFeet, auAcres), ' ',
    ConvFamilyToDescription(ConvTypeToFamily(duFeet, duMiles)));
  WriteLn('unknown: ', ConvTypeToDescription(TConvType(60000)), ' ', ConvFamilyToDescription(TConvFamily(999)));
  WriteLn('as text: ', ConvUnitToStr(3.5, duMeters), ' / ', ConvUnitToStr(-40, tuFahrenheit));
  GConvUnitToStrFmt := '%g %s';
  WriteLn('  with %g: ', ConvUnitToStr(0.25, muOunces));
  GConvUnitToStrFmt := '%f %s';
  Value := StrToConvUnit('  12.5  Feet ', T);
  WriteLn('from text: ', Value:0:2, ' ', ConvTypeToDescription(T), ', ', TryStrToConvUnit('7', Value, T), ' ', Value:0:0, ' ',
    T = CIllegalConvType, ', ', TryStrToConvUnit('7 Parsnips', Value, T), ', ', TryStrToConvUnit('seven Feet', Value, T));
  try
    StrToConvUnit('lots of Feet', T);
  except
    on E: EConversionError do
      WriteLn('  ', E.ClassName, ': ', E.Message);
  end;
end;

procedure OwnFamily;
var
  Fruit, Other: TConvFamily;
  Bananas, Bunches, Crates, T: TConvType;
  Units: TConvTypeArray;
  All: TConvFamilyArray;
begin
  Fruit := RegisterConversionFamily('Fruit');
  Bananas := RegisterConversionType(Fruit, 'Bananas', 1);
  Bunches := RegisterConversionType(Fruit, 'Bunches', 6);
  Crates := RegisterConversionType(Fruit, 'Crates', 120);
  GetConvTypes(Fruit, Units);
  GetConvFamilies(All);
  WriteLn('fruit: ', Length(Units), ' units of ', Length(All), ' families; 3 crates ', Convert(3, Crates, Bunches):0:0,
    ' bunches, 45 bananas ', Convert(45, Bananas, Bunches):0:2, ' bunches, ', ConvUnitToStr(Convert(2, Crates, Bananas), Bananas));
  try
    RegisterConversionType(Fruit, 'bunches', 5);
  except
    on E: EConversionError do
      WriteLn('  ', E.ClassName, ': ', E.Message);
  end;
  try
    RegisterConversionType(Fruit, 'Nothing', 0);
  except
    on E: EConversionError do
      WriteLn('  ', E.ClassName, ': ', E.Message);
  end;
  try
    RegisterConversionFamily('FRUIT');
  except
    on E: EConversionError do
      WriteLn('  ', E.ClassName, ': ', E.Message);
  end;
  try
    Convert(1, Bananas, muGrams);
  except
    on E: EConversionError do
      WriteLn('  ', E.ClassName, ': ', E.Message);
  end;
  try
    Convert(1, duMiles, tuHours, duKilometers, muGrams);
  except
    on E: EConversionError do
      WriteLn('  ', E.ClassName, ': ', E.Message);
  end;
  UnregisterConversionType(Bunches);
  WriteLn('without bunches: ', DescriptionToConvType('Bunches', T), ' ', CompatibleConversionTypes(Bananas, Bunches), ' ',
    ConvTypeToDescription(Bunches) = Format('[$%.8x]', [Integer(Bunches)]));
  UnregisterConversionFamily(Fruit);
  Other := RegisterConversionFamily('Fruit');
  GetConvFamilies(All);
  WriteLn('unregistered: ', DescriptionToConvType('Bananas', T), ' ', CompatibleConversionType(Crates, Fruit), ', registered again ',
    Other <> Fruit, ' ', Length(All), ' families');
end;

begin
  Families;
  Temperatures;
  Times;
  Arithmetic;
  Descriptions;
  OwnFamily;
end.

(* Output:
families: 6
Distance: 31 units
  Micromicrons 1E-012
  Angstroms 1E-010
  Millimicrons 1E-009
  Microns 1E-006
  Millimeters 0.001
  Centimeters 0.01
  Decimeters 0.1
  Meters 1
  Decameters 10
  Hectometers 100
  Kilometers 1000
  Megameters 1000000
  Gigameters 1000000000
  Inches 0.0254
  Feet 0.3048
  Yards 0.9144
  Miles 1609.344
  NauticalMiles 1852
  AstronomicalUnits 149597870700
  LightYears 9.46073047258E015
  Parsecs 3.08567758149E016
  Cubits 0.4572
  Fathoms 1.8288
  Furlongs 201.168
  Hands 0.1016
  Paces 0.762
  Rods 5.0292
  Chains 20.1168
  Links 0.201168
  Picas 0.00423333333333
  Points 0.000352777777778
  there and back: 961 pairs, 0 off
Area: 16 units
  SquareMillimeters 1E-006
  SquareCentimeters 0.0001
  SquareDecimeters 0.01
  SquareMeters 1
  SquareDecameters 100
  SquareHectometers 10000
  SquareKilometers 1000000
  SquareInches 0.00064516
  SquareFeet 0.09290304
  SquareYards 0.83612736
  SquareMiles 2589988.11034
  Acres 4046.8564224
  Centares 1
  Ares 100
  Hectares 10000
  SquareRods 25.29285264
  there and back: 256 pairs, 0 off
Volume: 48 units
  CubicMillimeters 1E-009
  CubicCentimeters 1E-006
  CubicDecimeters 0.001
  CubicMeters 1
  CubicDecameters 1000
  CubicHectometers 1000000
  CubicKilometers 1000000000
  CubicInches 1.6387064E-005
  CubicFeet 0.028316846592
  CubicYards 0.764554857984
  CubicMiles 4168181825.44
  MilliLiters 1E-006
  CentiLiters 1E-005
  DeciLiters 0.0001
  Liters 0.001
  DecaLiters 0.01
  HectoLiters 0.1
  KiloLiters 1
  AcreFeet 1233.48183755
  AcreInches 102.790153129
  Cords 3.62455636378
  CordFeet 0.453069545472
  Decisteres 0.1
  Steres 1
  Decasteres 10
  FluidGallons 0.003785411784
  FluidQuarts 0.000946352946
  FluidPints 0.000473176473
  FluidCups 0.0002365882365
  FluidGills 0.00011829411825
  FluidOunces 2.95735295625E-005
  FluidTablespoons 1.47867647813E-005
  FluidTeaspoons 4.92892159375E-006
  DryGallons 0.00440488377086
  DryQuarts 0.00110122094272
  DryPints 0.000550610471358
  DryPecks 0.00880976754172
  DryBuckets 0.0176195350834
  DryBushels 0.0352390701669
  UKGallons 0.00454609
  UKPottle 0.002273045
  UKQuarts 0.0011365225
  UKPints 0.00056826125
  UKGills 0.0001420653125
  UKOunces 2.84130625E-005
  UKPecks 0.00909218
  UKBuckets 0.01818436
  UKBushels 0.03636872
  there and back: 2304 pairs, 0 off
Mass: 17 units
  Nanograms 1E-009
  Micrograms 1E-006
  Milligrams 0.001
  Centigrams 0.01
  Decigrams 0.1
  Grams 1
  Decagrams 10
  Hectograms 100
  Kilograms 1000
  MetricTons 1000000
  Drams 1.77184519531
  Grains 0.06479891
  LongTons 1016046.9088
  Tons 907184.74
  Ounces 28.349523125
  Pounds 453.59237
  Stones 6350.29318
  there and back: 289 pairs, 0 off
Temperature: 5 units
  there and back: 25 pairs, 0 off
Time: 15 units
  MilliSeconds 1.15740740741E-008
  Seconds 1.15740740741E-005
  Minutes 0.000694444444444
  Hours 0.0416666666667
  Days 1
  Weeks 7
  Fortnights 14
  Months 30.436875
  Years 365.2425
  Decades 3652.425
  Centuries 36524.25
  Millennia 365242.5
  DateTime 1
  JulianDate -2415017.5
  ModifiedJulianDate -15017
  there and back: 195 pairs, 0 off
-40 C: -40 F, 233.15 K, 419.67 R, -32 Re
0 C: 32 F, 273.15 K, 491.67 R, 0 Re
100 C: 212 F, 373.15 K, 671.67 R, 80 Re
98.6 F: 37 C, 0 K: -459.67 F, 0 R: 0 K; routines 100 80
a week 168 hours, a year 365.2425 days, a month 30.436875 days, a century 100 years, a day 86400000 ms
day 0: Julian 2415018.5, modified 15018; 2000-01-01 12:00: Julian 2451545; Julian 2451545 as a date 2000-01-01 12:00
60 mph: 96.5606 km/h, 26.8224 m/s; 1 l/100km: 235.215 miles per US gallon
1 ft + 6 in = 18 in, 1 yd - 1 ft = 2 ft, 1 m + 1 ft = 130.48 cm
compared: 0 1 1, the same: TRUE TRUE FALSE
1 acre 4046.86 sq m, 1 sq mi 640 acres, 1 cubic ft 28.3168 l, 1 stone 14 lb, 1 nautical mile 1.15078 mi, 1 pica 12 pt
found: TRUE TRUE TRUE TRUE FALSE TRUE TRUE TRUE FALSE
families of: Volume 0 TRUE FALSE TRUE FALSE Distance
unknown: [$0000EA60] [$000003E7]
as text: 3.50 Meters / -40.00 Fahrenheit
  with %g: 0.25 Ounces
from text: 12.50 Feet, TRUE 7 TRUE, FALSE, FALSE
  EConversionError: Could not parse lots of Feet
fruit: 3 units of 7 families; 3 crates 60 bunches, 45 bananas 7.50 bunches, 240.00 Bananas
  EConversionError: Conversion type (bunches) already registered in Fruit
  EConversionError: Nothing has a factor of zero
  EConversionError: Conversion family (FRUIT) already registered
  EConversionError: Incompatible conversion types [Bananas, Grams]
  EConversionError: Incompatible conversion types [Miles - Hours, Kilometers - Grams]
without bunches: FALSE FALSE TRUE
unregistered: FALSE FALSE, registered again TRUE 7 families
*)
