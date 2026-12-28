program ClassPropertyInstanceField;

{$APPTYPE CONSOLE}

// A class property whose reader, or whose writer where it is assigned, is an instance field (E2355 at its declaration),
// used where no object is: E2124 naming the field, at the property's name (TO-DO-PAS "Native Pascal: E2124 for a Class
// Property Whose Reader Is an Instance Field"): bare in a class method of its type or a descendant's, a static one, a
// routine nested in one, a record's, a helper's, in any method of a type nested in its own, in a with statement over the
// type, and through a type, a generic type's instance or a class reference's value, Self in a class method too; not bare
// in an instance method, nor through an object's or a record's value. A reader or a writer that is a method, an instance
// one or a class method that is not static, is not checked where it is used. Two on a line within 10 columns are one.
// dcc64 37.0's lines (an old-style object type's class method that is not static takes its instance members, which npas
// refuses: left out here). Written for these checks.

type
  TA = class
  private
    FI: Integer;
    class var CV: Integer;
    function GetI0: Integer;
    procedure SetI(V: Integer);
    class function CGet2: Integer;
    class function CGet: Integer; static;
  public
    class property C1: Integer read FI;
    class property C2: Integer read GetI0;
    class property C3: Integer read CGet2;
    class property C4: Integer read FI write FI;
    class property C5: Integer read CV write FI;
    class property C6: Integer read FI write CV;
    class property C7: Integer write SetI;
    class property C8: Integer read CGet;
    class procedure M;
    class procedure S; static;
    procedure N;
    type
      TIn = class
        procedure Q;
        class procedure CQ;
      end;
  end;
  TAC = class of TA;
  TB = class(TA)
    class procedure MB;
  end;
  TR = record
    FI: Integer;
    class property R1: Integer read FI;
    class procedure RS; static;
    procedure RN;
  end;
  TG<T> = class
    FI: Integer;
    class property G1: Integer read FI;
  end;
  TH = class helper for TA
    class procedure HM;
    procedure HN;
  end;
  TO1 = object
    FI: Integer;
    class property O1: Integer read FI;
    class procedure OS; static;
  end;

function TA.GetI0: Integer; begin Result := 0; end;
procedure TA.SetI(V: Integer); begin end;
class function TA.CGet2: Integer; begin Result := 0; end;
class function TA.CGet: Integer; begin Result := 0; end;

class procedure TA.M;
var I: Integer;
begin
  I := C1;
  I := C2;
  I := C3;
  C4 := 1;
  C5 := 1;
  I := Self.C1;
  C6 := 1;
end;

class procedure TA.S;
var I: Integer;
begin
  I := C1;
end;

procedure TA.N;
var I: Integer;
begin
  I := C1;
  I := C2;
  C4 := 1;
  I := Self.C1;
  I := TA.C1;
  with TA do I := C1;
end;

procedure TA.TIn.Q;
var I: Integer;
begin
  I := C1;
end;

class procedure TA.TIn.CQ;
var I: Integer;
begin
  I := C1;
end;

class procedure TB.MB;
var I: Integer;
  procedure Nested;
  begin
    I := C1;
  end;
begin
  I := C1;
  I := TB.C1;
end;

class procedure TR.RS;
var I: Integer;
begin
  I := R1;
end;

procedure TR.RN;
var I: Integer;
begin
  I := R1;
  I := TR.R1;
end;

class procedure TH.HM;
var I: Integer;
begin
  I := C1;
end;

procedure TH.HN;
var I: Integer;
begin
  I := C1;
end;

class procedure TO1.OS;
var I: Integer;
begin
  I := O1;
end;

var
  A: TA;
  B: TB;
  I: Integer;
  R: TR;
  C: TAC;
  O: TO1;
begin
  I := TA.C1;
  I := TA.C2;
  I := TA.C3;
  I := TA.C4;
  TA.C4 := 1;
  TA.C5 := 1;
  I := TA.C6;
  TA.C6 := 1;
  TA.C7 := 1;
  I := A.C1;
  I := A.C2;
  A.C4 := 2;
  I := C.C1;
  I := TR.R1;
  I := R.R1;
  I := TA.C8;
  WriteLn(TA.C1);
  I := TB.C1;
  I := B.C1;
  I := TG<Integer>.G1;
  with TA do I := C1;
  with B do I := C1;
  I := TA.C1 + TA.C1;
  TA.C4 := TA.C4;
  I := TO1.O1;
  I := O.O1;
end.
