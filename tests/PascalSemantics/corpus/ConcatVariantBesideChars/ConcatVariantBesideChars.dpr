program ConcatVariantBesideChars;

{ Concat of a Variant beside a character pointer or an array of AnsiChar, as dcc64 37.0 warns of it and refuses it
  (TO-DO-PAS "Native Pascal: W1058 Before Concat's E2010 With a Variant, and SysUtils' StrLen of a PAnsiChar", its probes;
  Binder.Intrinsics.cs' StringConcatRefused): W1058 'Variant' to 'ShortString' once for the join, also where an argument
  after it is no text and E2010 'AnsiString' follows (an integer, a real, a Boolean), whatever the order of the Variant
  and the pointer; a Variant beside an integer first, or beside an AnsiString, refused by nothing. }

{$APPTYPE CONSOLE}

uses
  System.Variants;

var
  V, V2: Variant;
  PA: PAnsiChar;
  PW: PWideChar;
  I: Integer;
  S: string;
  A: AnsiString;
  D: Double;
  B: Boolean;

procedure Refused;
begin
  S := Concat(V, PA, I);
  S := Concat(PA, V, I);
  S := Concat(V, PW, I);
  A := Concat(V, PA, I);
  S := Concat(V, V2, PA, I);
  S := Concat(V, PA, I, V2);
  S := Concat(V, PA, 'x', I);
  S := Concat(V, PA, I, I);
  S := Concat(V, PA, D);
  S := Concat(V, PA, B);
end;

procedure Taken;
begin
  S := Concat(V, I);
  S := Concat(PA, I);
  S := Concat(V, A, I);
  S := Concat(V, PA, V2);
  S := Concat(V, PA);
  S := Concat(V, PA, 'x');
  S := Concat(I, V, PA);
  S := Concat(V, 'x', I);
  S := Concat(V, I, PA);
end;

begin
  Refused;
  Taken;
end.
