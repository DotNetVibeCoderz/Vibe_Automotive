# Automotive.Net.Units

[All packages](README.md)

## Acceleration

`struct` in `Automotive.Net.Units`

A Acceleration stored in MetersPerSecondSquared (m/s2).

| Member | Description |
|---|---|
| `new Acceleration(double MetersPerSecondSquared)` | A Acceleration stored in MetersPerSecondSquared (m/s2). |
| `double MetersPerSecondSquared` |  |
| `Acceleration Zero` |  |
| `double StandardGravities` |  |
| `Acceleration FromMetersPerSecondSquared(double value)` |  |
| `Acceleration FromStandardGravities(double value)` |  |
| `int CompareTo(Acceleration other)` |  |
| `Acceleration Parse(string text)` | Parses text such as `"1.5 g0"`. A number without a symbol is read as m/s2. |
| `bool TryParse(string text, ref Acceleration value)` |  |
| `string ToString(string symbol)` | Formats in the given unit symbol; the default is m/s2. |

## Angle

`struct` in `Automotive.Net.Units`

A Angle stored in Radians (rad).

| Member | Description |
|---|---|
| `new Angle(double Radians)` | A Angle stored in Radians (rad). |
| `double Radians` |  |
| `Angle Zero` |  |
| `double Degrees` |  |
| `Angle FromRadians(double value)` |  |
| `Angle FromDegrees(double value)` |  |
| `int CompareTo(Angle other)` |  |
| `Angle Parse(string text)` | Parses text such as `"1.5 deg"`. A number without a symbol is read as rad. |
| `bool TryParse(string text, ref Angle value)` |  |
| `string ToString(string symbol)` | Formats in the given unit symbol; the default is rad. |

## AngularSpeed

`struct` in `Automotive.Net.Units`

A AngularSpeed stored in RadiansPerSecond (rad/s).

| Member | Description |
|---|---|
| `new AngularSpeed(double RadiansPerSecond)` | A AngularSpeed stored in RadiansPerSecond (rad/s). |
| `double RadiansPerSecond` |  |
| `AngularSpeed Zero` |  |
| `double RevolutionsPerMinute` |  |
| `AngularSpeed FromRadiansPerSecond(double value)` |  |
| `AngularSpeed FromRevolutionsPerMinute(double value)` |  |
| `int CompareTo(AngularSpeed other)` |  |
| `AngularSpeed Parse(string text)` | Parses text such as `"1.5 rpm"`. A number without a symbol is read as rad/s. |
| `bool TryParse(string text, ref AngularSpeed value)` |  |
| `string ToString(string symbol)` | Formats in the given unit symbol; the default is rad/s. |

## Area

`struct` in `Automotive.Net.Units`

A Area stored in SquareMeters (m2).

| Member | Description |
|---|---|
| `new Area(double SquareMeters)` | A Area stored in SquareMeters (m2). |
| `double SquareMeters` |  |
| `Area Zero` |  |
| `double SquareMillimeters` |  |
| `double SquareCentimeters` |  |
| `Area FromSquareMeters(double value)` |  |
| `Area FromSquareMillimeters(double value)` |  |
| `Area FromSquareCentimeters(double value)` |  |
| `int CompareTo(Area other)` |  |
| `Area Parse(string text)` | Parses text such as `"1.5 mm2"`. A number without a symbol is read as m2. |
| `bool TryParse(string text, ref Area value)` |  |
| `string ToString(string symbol)` | Formats in the given unit symbol; the default is m2. |

## Current

`struct` in `Automotive.Net.Units`

A Current stored in Amperes (A).

| Member | Description |
|---|---|
| `new Current(double Amperes)` | A Current stored in Amperes (A). |
| `double Amperes` |  |
| `Current Zero` |  |
| `double Milliamperes` |  |
| `Current FromAmperes(double value)` |  |
| `Current FromMilliamperes(double value)` |  |
| `int CompareTo(Current other)` |  |
| `Current Parse(string text)` | Parses text such as `"1.5 mA"`. A number without a symbol is read as A. |
| `bool TryParse(string text, ref Current value)` |  |
| `string ToString(string symbol)` | Formats in the given unit symbol; the default is A. |

## Density

`struct` in `Automotive.Net.Units`

A Density stored in KilogramsPerCubicMeter (kg/m3).

| Member | Description |
|---|---|
| `new Density(double KilogramsPerCubicMeter)` | A Density stored in KilogramsPerCubicMeter (kg/m3). |
| `double KilogramsPerCubicMeter` |  |
| `Density Zero` |  |
| `Density FromKilogramsPerCubicMeter(double value)` |  |
| `int CompareTo(Density other)` |  |
| `Density Parse(string text)` | Parses text such as `"1.5 kg/m3"`. A number without a symbol is read as kg/m3. |
| `bool TryParse(string text, ref Density value)` |  |
| `string ToString(string symbol)` | Formats in the given unit symbol; the default is kg/m3. |

## ElectricCharge

`struct` in `Automotive.Net.Units`

A ElectricCharge stored in Coulombs (C).

| Member | Description |
|---|---|
| `new ElectricCharge(double Coulombs)` | A ElectricCharge stored in Coulombs (C). |
| `double Coulombs` |  |
| `ElectricCharge Zero` |  |
| `double AmpereHours` |  |
| `ElectricCharge FromCoulombs(double value)` |  |
| `ElectricCharge FromAmpereHours(double value)` |  |
| `int CompareTo(ElectricCharge other)` |  |
| `ElectricCharge Parse(string text)` | Parses text such as `"1.5 Ah"`. A number without a symbol is read as C. |
| `bool TryParse(string text, ref ElectricCharge value)` |  |
| `string ToString(string symbol)` | Formats in the given unit symbol; the default is C. |

## Energy

`struct` in `Automotive.Net.Units`

A Energy stored in Joules (J).

| Member | Description |
|---|---|
| `new Energy(double Joules)` | A Energy stored in Joules (J). |
| `double Joules` |  |
| `Energy Zero` |  |
| `double Kilojoules` |  |
| `double Megajoules` |  |
| `double WattHours` |  |
| `double KilowattHours` |  |
| `Energy FromJoules(double value)` |  |
| `Energy FromKilojoules(double value)` |  |
| `Energy FromMegajoules(double value)` |  |
| `Energy FromWattHours(double value)` |  |
| `Energy FromKilowattHours(double value)` |  |
| `int CompareTo(Energy other)` |  |
| `Energy Parse(string text)` | Parses text such as `"1.5 kJ"`. A number without a symbol is read as J. |
| `bool TryParse(string text, ref Energy value)` |  |
| `string ToString(string symbol)` | Formats in the given unit symbol; the default is J. |

## Force

`struct` in `Automotive.Net.Units`

A Force stored in Newtons (N).

| Member | Description |
|---|---|
| `new Force(double Newtons)` | A Force stored in Newtons (N). |
| `double Newtons` |  |
| `Force Zero` |  |
| `double Kilonewtons` |  |
| `double PoundsForce` |  |
| `Force FromNewtons(double value)` |  |
| `Force FromKilonewtons(double value)` |  |
| `Force FromPoundsForce(double value)` |  |
| `int CompareTo(Force other)` |  |
| `Force Parse(string text)` | Parses text such as `"1.5 kN"`. A number without a symbol is read as N. |
| `bool TryParse(string text, ref Force value)` |  |
| `string ToString(string symbol)` | Formats in the given unit symbol; the default is N. |

## IQuantity\<TSelf>

`interface` in `Automotive.Net.Units`

Contract shared by every physical quantity. Values are always stored in SI base units.

| Member | Description |
|---|---|
| `ReadOnlySpan<ValueTuple<string, double>> UnitTable` | Unit symbols and their factor to SI. The first entry is the SI unit. |
| `double SiValue` |  |
| `TSelf FromSi(double value)` |  |

## Length

`struct` in `Automotive.Net.Units`

A Length stored in Meters (m).

| Member | Description |
|---|---|
| `new Length(double Meters)` | A Length stored in Meters (m). |
| `double Meters` |  |
| `Length Zero` |  |
| `double Millimeters` |  |
| `double Kilometers` |  |
| `double Inches` |  |
| `double Miles` |  |
| `Length FromMeters(double value)` |  |
| `Length FromMillimeters(double value)` |  |
| `Length FromKilometers(double value)` |  |
| `Length FromInches(double value)` |  |
| `Length FromMiles(double value)` |  |
| `int CompareTo(Length other)` |  |
| `Length Parse(string text)` | Parses text such as `"1.5 mm"`. A number without a symbol is read as m. |
| `bool TryParse(string text, ref Length value)` |  |
| `string ToString(string symbol)` | Formats in the given unit symbol; the default is m. |

## Mass

`struct` in `Automotive.Net.Units`

A Mass stored in Kilograms (kg).

| Member | Description |
|---|---|
| `new Mass(double Kilograms)` | A Mass stored in Kilograms (kg). |
| `double Kilograms` |  |
| `Mass Zero` |  |
| `double Grams` |  |
| `double Tonnes` |  |
| `double Pounds` |  |
| `Mass FromKilograms(double value)` |  |
| `Mass FromGrams(double value)` |  |
| `Mass FromTonnes(double value)` |  |
| `Mass FromPounds(double value)` |  |
| `int CompareTo(Mass other)` |  |
| `Mass Parse(string text)` | Parses text such as `"1.5 g"`. A number without a symbol is read as kg. |
| `bool TryParse(string text, ref Mass value)` |  |
| `string ToString(string symbol)` | Formats in the given unit symbol; the default is kg. |

## Physics

`static class` in `Automotive.Net.Units`

Dimensional relations between quantities.

| Member | Description |
|---|---|
| `double Gravity` | Standard gravity, m/s². |
| `Power Times(Torque torque, AngularSpeed speed)` |  |
| `Power Times(Force force, Speed speed)` |  |
| `Power Times(Voltage voltage, Current current)` |  |
| `Torque AtRadius(Force force, Length radius)` |  |
| `Force Times(Mass mass, Acceleration acceleration)` |  |
| `Energy Over(Power power, TimeSpan duration)` |  |
| `Length Over(Speed speed, TimeSpan duration)` |  |
| `Force Weight(Mass mass)` |  |
| `Energy KineticEnergy(Mass mass, Speed speed)` |  |

## Power

`struct` in `Automotive.Net.Units`

A Power stored in Watts (W).

| Member | Description |
|---|---|
| `new Power(double Watts)` | A Power stored in Watts (W). |
| `double Watts` |  |
| `Power Zero` |  |
| `double Kilowatts` |  |
| `double MetricHorsepower` |  |
| `double MechanicalHorsepower` |  |
| `Power FromWatts(double value)` |  |
| `Power FromKilowatts(double value)` |  |
| `Power FromMetricHorsepower(double value)` |  |
| `Power FromMechanicalHorsepower(double value)` |  |
| `int CompareTo(Power other)` |  |
| `Power Parse(string text)` | Parses text such as `"1.5 kW"`. A number without a symbol is read as W. |
| `bool TryParse(string text, ref Power value)` |  |
| `string ToString(string symbol)` | Formats in the given unit symbol; the default is W. |

## Pressure

`struct` in `Automotive.Net.Units`

A Pressure stored in Pascals (Pa).

| Member | Description |
|---|---|
| `new Pressure(double Pascals)` | A Pressure stored in Pascals (Pa). |
| `double Pascals` |  |
| `Pressure Zero` |  |
| `double Kilopascals` |  |
| `double Megapascals` |  |
| `double Bars` |  |
| `double PoundsPerSquareInch` |  |
| `Pressure FromPascals(double value)` |  |
| `Pressure FromKilopascals(double value)` |  |
| `Pressure FromMegapascals(double value)` |  |
| `Pressure FromBars(double value)` |  |
| `Pressure FromPoundsPerSquareInch(double value)` |  |
| `int CompareTo(Pressure other)` |  |
| `Pressure Parse(string text)` | Parses text such as `"1.5 kPa"`. A number without a symbol is read as Pa. |
| `bool TryParse(string text, ref Pressure value)` |  |
| `string ToString(string symbol)` | Formats in the given unit symbol; the default is Pa. |

## QuantityJsonConverter\<T>

`class` in `Automotive.Net.Units`

Writes quantities as text with a unit (`"1450 kg"`) and also reads plain SI numbers.

| Member | Description |
|---|---|
| `T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)` |  |
| `void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)` |  |

## QuantityText

`static class` in `Automotive.Net.Units`

Text conversion for quantities.

| Member | Description |
|---|---|
| `T Parse<T>(string text)` |  |
| `bool TryParse<T>(string text, ref T value)` |  |
| `string Format<T>(T quantity, string symbol)` |  |

## Speed

`struct` in `Automotive.Net.Units`

A Speed stored in MetersPerSecond (m/s).

| Member | Description |
|---|---|
| `new Speed(double MetersPerSecond)` | A Speed stored in MetersPerSecond (m/s). |
| `double MetersPerSecond` |  |
| `Speed Zero` |  |
| `double KilometersPerHour` |  |
| `double MilesPerHour` |  |
| `Speed FromMetersPerSecond(double value)` |  |
| `Speed FromKilometersPerHour(double value)` |  |
| `Speed FromMilesPerHour(double value)` |  |
| `int CompareTo(Speed other)` |  |
| `Speed Parse(string text)` | Parses text such as `"1.5 km/h"`. A number without a symbol is read as m/s. |
| `bool TryParse(string text, ref Speed value)` |  |
| `string ToString(string symbol)` | Formats in the given unit symbol; the default is m/s. |

## Temperature

`struct` in `Automotive.Net.Units`

An absolute temperature. It is separate from the generated quantities because Celsius has an offset.

| Member | Description |
|---|---|
| `new Temperature(double Kelvins)` | An absolute temperature. It is separate from the generated quantities because Celsius has an offset. |
| `double Kelvins` |  |
| `double Celsius` |  |
| `double Fahrenheit` |  |
| `Temperature FromKelvins(double value)` |  |
| `Temperature FromCelsius(double value)` |  |
| `Temperature FromFahrenheit(double value)` |  |
| `int CompareTo(Temperature other)` |  |

## Torque

`struct` in `Automotive.Net.Units`

A Torque stored in NewtonMeters (Nm).

| Member | Description |
|---|---|
| `new Torque(double NewtonMeters)` | A Torque stored in NewtonMeters (Nm). |
| `double NewtonMeters` |  |
| `Torque Zero` |  |
| `double PoundFeet` |  |
| `Torque FromNewtonMeters(double value)` |  |
| `Torque FromPoundFeet(double value)` |  |
| `int CompareTo(Torque other)` |  |
| `Torque Parse(string text)` | Parses text such as `"1.5 lbft"`. A number without a symbol is read as Nm. |
| `bool TryParse(string text, ref Torque value)` |  |
| `string ToString(string symbol)` | Formats in the given unit symbol; the default is Nm. |

## Voltage

`struct` in `Automotive.Net.Units`

A Voltage stored in Volts (V).

| Member | Description |
|---|---|
| `new Voltage(double Volts)` | A Voltage stored in Volts (V). |
| `double Volts` |  |
| `Voltage Zero` |  |
| `double Millivolts` |  |
| `Voltage FromVolts(double value)` |  |
| `Voltage FromMillivolts(double value)` |  |
| `int CompareTo(Voltage other)` |  |
| `Voltage Parse(string text)` | Parses text such as `"1.5 mV"`. A number without a symbol is read as V. |
| `bool TryParse(string text, ref Voltage value)` |  |
| `string ToString(string symbol)` | Formats in the given unit symbol; the default is V. |

## Volume

`struct` in `Automotive.Net.Units`

A Volume stored in CubicMeters (m3).

| Member | Description |
|---|---|
| `new Volume(double CubicMeters)` | A Volume stored in CubicMeters (m3). |
| `double CubicMeters` |  |
| `Volume Zero` |  |
| `double Liters` |  |
| `double CubicCentimeters` |  |
| `Volume FromCubicMeters(double value)` |  |
| `Volume FromLiters(double value)` |  |
| `Volume FromCubicCentimeters(double value)` |  |
| `int CompareTo(Volume other)` |  |
| `Volume Parse(string text)` | Parses text such as `"1.5 L"`. A number without a symbol is read as m3. |
| `bool TryParse(string text, ref Volume value)` |  |
| `string ToString(string symbol)` | Formats in the given unit symbol; the default is m3. |
