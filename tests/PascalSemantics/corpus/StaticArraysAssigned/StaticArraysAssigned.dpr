program StaticArraysAssigned;

{ One static array assigned to another of another type, as dcc64 37.0 reports it: two of one name E2008 (two of no name
  declared apart, an array[Boolean] and an array[0..1], an array['a'..'b'] and an array[97..98], two dimensions and an
  array of arrays, two of high bounds below 0, a typed constant's, a record's field's, an element's), two of other
  names E2010 naming them (other bounds, another element type, a named type, a dynamic array); an anonymous static
  array given to a named one's parameter E2010. (TO-DO-PAS "Native Pascal: Two Anonymous Static Arrays Assigned", its
  probes.) }

{$APPTYPE CONSOLE}

type
  TA = array[0..1] of Integer;
  TR = record F: array[0..1] of Integer; end;

const
  CA: array[0..1] of Integer = (1, 2);

var
  A: array[0..1] of Integer; B: array[0..1] of Integer; C, E: array[0..1] of Integer;
  SBo: array[Boolean] of Integer; SC: array['a'..'b'] of Integer; S97: array[97..98] of Integer;
  SM: array[0..1, 0..1] of Integer; SAA: array[0..1] of array[0..1] of Integer;
  SN1: array[-5..-4] of Integer; SN2: array[-3..-2] of Integer; R: TR; ATA: array[0..1] of TA; BTA: array[0..1] of TA;
  SCh1, SCh2: array[0..1] of Char; SCh3: array[0..1] of Char; S1, S2: array[0..1] of string;
  A2: array[0..2] of Integer; AB: array[0..1] of Byte; NA: TA; D: array of Integer; A12: array[1..2] of Integer;
  ANI: array[0..1] of NativeInt; AI64: array[0..1] of Int64;

procedure P(X: TA); begin end;

procedure OneName;
begin
  A := B;
  C := E;
  SBo := A;
  SC := S97;
  SM := SAA;
  SN1 := SN2;
  A := CA;
  R.F := A;
  A := R.F;
  ATA := BTA;
  SAA[0] := A;
  SCh1 := SCh3;
  SCh1 := SCh2;
  S1 := S2;
  ANI := AI64;
end;

procedure OtherNames;
begin
  A := A2;
  A := AB;
  NA := A;
  A := NA;
  A := SN2;
  D := A;
  A := D;
  A12 := A;
  P(A);
end;

begin
  OneName;
  OtherNames;
end.
