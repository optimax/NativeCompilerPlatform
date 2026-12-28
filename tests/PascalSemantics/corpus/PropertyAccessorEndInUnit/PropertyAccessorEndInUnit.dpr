program PropertyAccessorEndInUnit;

{$APPTYPE CONSOLE}

// A property's accessor followed by a dot in a used unit, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A Property
// Accessor's Dot in a Used Unit and After a class var Accessor, as dcc64"): the dot taken for the property's semicolon
// and what follows read as the type's next members, the unit parsed again as the main source is; then F2063 at its
// name. dcc64's lines. Written for these checks.

uses
  PropertyAccessorEndInUnitUnit;

begin
end.
