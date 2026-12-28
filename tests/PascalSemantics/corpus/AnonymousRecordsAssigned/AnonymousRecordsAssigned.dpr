program AnonymousRecordsAssigned;

{ Records and enumerations of no name assigned, as dcc64 37.0 reports them: E2010 naming each by the number the program
  gives the types it numbers in the order it declares them, a class, records, enumerations and dynamic arrays among
  them, sets, static arrays, pointers and subranges not (A ':2' after the class TC, E ':5' after a dynamic array); a
  record inside another after its holder's number ('::7.:1'); another unit's after the unit's name ('RecordsUnit.:1');
  a routine's numbered so from 1, so that one of the routine's and one of the program's of one number (a record and an
  enumeration too), a routine's type and the program's of its name too, are E2008, in an assignment and as an argument.
  (TO-DO-PAS "Native Pascal: Two Anonymous Records Assigned", its probes.) }

{$APPTYPE CONSOLE}

uses
  RecordsUnit;

type
  TR = record X: Integer; end;
  TE = (te1, te2);
  TC = class end;

var
  A: record X: Integer; end;
  B: record X: Integer; end;
  S: set of Byte; D: array of Integer; P: ^Integer; SR: 1..5;
  E: (e1, e2);
  C: record X: Integer; end;
  H: record X: Integer; R: record Z: Integer; end; end;
  G: TR; GE: TE; V: Variant; I: Integer;

procedure Take(X: TR); begin end;

procedure Numbered;
begin
  A := B;
  B := A;
  C := A;
  E := A;
  H.R := A;
  V := A;
  A := 1;
  I := A;
  G := A;
  A := G;
  A := UA;
  UB := A;
end;

procedure LocalRecords;
var
  L1: record X: Integer; end;
  L2: record X: Integer; end;
begin
  A := L1;
  A := L2;
  B := L2;
  L1 := L2;
end;

procedure LocalEnumeration;
var
  LR: record X: Integer; end;
  LE: (l1, l2);
begin
  A := LE;
  E := LE;
  B := LR;
end;

procedure LocalTypes;
type
  TR = record X: Integer; end;
  TE = record Y: Integer; end;
var
  L: TR; LE: TE;
begin
  G := L;
  L := G;
  GE := LE;
  Take(L);
end;

begin
  Numbered;
  LocalRecords;
  LocalEnumeration;
  LocalTypes;
end.
