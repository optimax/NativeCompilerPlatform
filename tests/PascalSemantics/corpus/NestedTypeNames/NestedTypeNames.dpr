program NestedTypeNames;

{ A type a class or a record declares named in E2010 after the types it is declared in, as dcc64 37.0 names it (TO-DO-PAS
  "Native Pascal: Nested Types Named After Their Outer Class in E2010"): 'TC.TN', 'TC.TInner.TDeep', 'TR.TRN', another
  unit's after the unit's name ('NestedTypeNamesUnit.TUC.TUN'), one of no name it holds ':TC.TN.:1', a routine's
  class's 'TL.TLN', a generic class's instance's as before ('TG<Integer>.TGN'); a class's name as a value 'class of' its
  name so ('class of TC.TK', 'class of NestedTypeNamesUnit.TUK'); an array's element after its unit's name only where
  the array is another unit's ('array of TUC.TUN', 'array of TList' of the program's variables; 'array of
  System.Classes.TList', 'array of NestedTypeNamesUnit.TUC.TUN' of the unit's). }

{$APPTYPE CONSOLE}

uses
  System.Classes, NestedTypeNamesUnit, NestedTypeNames.Second;

type
  TC = class
  type
    TN = record
      F: record A: Integer; end;
      E: (x1, x2);
    end;
    TE = (e1, e2);
    TK = class end;
    TKR = class of TK;
    TInner = class
    type
      TDeep = record Y: Integer; end;
    end;
    TArr = array of Integer;
    TSet = set of (s1, s2);
  var
    F: record A: Integer; end;
  end;
  TR = record
  type
    TRN = record Z: Integer; end;
  var
    H: record B: Integer; end;
  end;
  TG<T> = class
  type
    TGN = record V: T; end;
  end;

procedure P;
type
  TL = class
  type
    TLN = record Q: Integer; end;
  end;
var
  LN: TL.TLN;
  I: Integer;
begin
  I := LN;
end;

var
  N: TC.TN;
  E: TC.TE;
  K: TC.TK;
  KR: TC.TKR;
  D: TC.TInner.TDeep;
  A: TC.TArr;
  St: TC.TSet;
  C: TC;
  R: TR;
  RN: TR.TRN;
  GN: TG<Integer>.TGN;
  UN: TUC.TUN;
  I: Integer;
  S: string;
  PN: ^TC.TN;
  AN: array of TC.TN;
  SN: array[1..2] of TC.TN;
  AU: array of TUC.TUN;
  AAU: array of array of TUC.TUN;
  AR: array of TURec;
  SR: array[1..2] of TURec;
  AL: array of TList;
  AV: array of TVRec;
begin
  I := N;
  I := E;
  I := K;
  I := KR;
  I := D;
  I := A;
  I := St;
  I := C.F;
  I := RN;
  I := R.H;
  I := GN;
  I := UN;
  N := I;
  S := N;
  I := PN;
  I := AN;
  I := SN;
  N := RN;
  E := I;
  I := N.F;
  I := N.E;
  I := UN.F;
  I := TC.TK;
  I := TUK;
  I := AU;
  I := AAU;
  I := AR;
  I := SR;
  I := AL;
  I := AV;
  I := UObj;
  I := UList;
  I := URecs;
  I := UVRecs;
  I := UNested;
  UN := N;
end.
