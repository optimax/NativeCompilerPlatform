program AnonymousTypeNames;

{ An enumeration or a record of no name of its own named in E2010 and E2014 as dcc64 37.0 names it (TO-DO-PAS "Native
  Pascal: Unnamed Enumerations and Records Named as dcc64"): ':' and its number among the types of no name its scope
  numbers, in their order, inner ones first, the digits from the last (':01' for 10); a dynamic array and a static array
  of managed elements take a number too, and so does a class or an object type declared, while a set, a subrange, a
  pointer, a procedural type, a file, an interface, a class reference, a helper and a static array of unmanaged elements
  do not; a record's, an object type's or a class's fields and its methods' locals are numbered in it and named after it
  (':TB.:1', '::31.:1'), a routine's locals in the routine. The unit's implementation takes a number too. Written for
  these checks. }

{$APPTYPE CONSOLE}

uses AnonymousTypeNamesUnit;

type
  TA = array of record X: Integer; end;
  TB = record
    F: (bfa, bfb);
    G: record H: Integer; end;
    procedure RM;
  end;
  TC = class
    F: (cfa, cfb);
    G: record H: Integer; end;
    procedure Meth;
    procedure Meth2;
  end;
  IFoo = interface
    procedure IM;
  end;
  TObj = object
    F: (ofa, ofb);
  end;
  TCR = class of TObject;
  TH = class helper for TObject
  end;

var
  I: Integer;
  E1: (ea1, eb1);
  R1: record X: Integer; end;
  S1: set of Byte;
  P1: ^Integer;
  Q1: procedure;
  M1: procedure of object;
  SR: 1..5;
  SS: string[5];
  FI: file of Integer;
  AI: array[0..1] of Integer;
  E2: (ea2, eb2);
  D1: array of Integer;
  E3: (ea3, eb3);
  AS1: array[0..1] of string;
  E4: (ea4, eb4);
  ST: set of (sx, sy);
  AE: array[0..1] of (ax, ay);
  AR: array[0..1] of record S: string; end;
  ARI: array[0..1] of record N: Integer; end;
  E5: (ea5, eb5);
  RR: record Inner: record W: Integer; end; end;
  E6: (ea6, eb6);
  T: TA;
  B: TB;
  C: TC;
  O: TObj;

const
  KE: (ka, kb) = ka;
  KR: record V: Integer; end = (V: 1);

procedure TB.RM;
var
  L: (rla, rlb);
begin
  I := L;
end;

procedure TC.Meth;
var
  L1: (la1, lb1);
  L2: record Z: Integer; end;
begin
  I := L1;
  I := L2;
  I := F;
  I := G;
end;

procedure TC.Meth2;
var
  L3: (la3, lb3);
begin
  I := L3;
end;

procedure Outer;
var
  O1: (oa1, ob1);

  procedure Inner;
  var
    N1: (na1, nb1);
  begin
    I := N1;
  end;

var
  O2: record Y: Integer; end;
begin
  I := O1;
  I := O2;
end;

var
  E7: (ea7, eb7);

begin
  I := T[0];
  I := E1;
  I := R1;
  I := E2;
  I := E3;
  I := E4;
  I := sx;
  I := ax;
  I := AR[0];
  I := ARI[0];
  I := E5;
  I := RR;
  I := RR.Inner;
  I := E6;
  I := B.F;
  I := B.G;
  I := C.F;
  I := C.G;
  I := O.F;
  I := KE;
  I := KR;
  I := E7;
  E1 := 5;
  R1 := I;
  E1;
  R1;
  RR.Inner;
  B.F;
end.
