program InstanceMembersOfOtherTypes;
{$APPTYPE CONSOLE}
// dcc64 37.0's E2124, E2233 and E2096 for instance members named where no object is: a record's static class
// method, an ancestor's members, a class reference variable, an anonymous method, inherited X, a helper's class
// method, a generic class's, and through the types (TO-DO-PAS "Native Pascal: E2124 and E2233 for Instance Members Where No Object Is").
uses System.SysUtils;
type
  TMeth = procedure of object;
  TRec = record
    X: Integer;
    FP: Integer;
    procedure M0;
    property P: Integer read FP write FP;
    class procedure CM; static;
  end;
  TBase = class
    BX: Integer;
    FBP: Integer;
    procedure BM;
    property BP: Integer read FBP;
  end;
  TFoo = class(TBase)
    X: Integer;
    class procedure CM;
  end;
  TFooClass = class of TFoo;
  TFooHelper = class helper for TFoo
    class procedure HCM;
  end;
  TGen<T> = class
    GX: T;
    class procedure GCM;
  end;

procedure TRec.M0; begin end;
procedure TBase.BM; begin end;

class procedure TRec.CM;
var I: Integer; M: TMeth;
begin
  X := 1;
  I := P;
  M := M0;
end;

class procedure TFoo.CM;
var
  I: Integer; M: TMeth; C: TFooClass; Proc: TProc;
begin
  BX := 1;
  I := BP;
  M := BM;
  C := TFoo;
  I := C.X;
  I := C.BP;
  M := C.BM;
  Proc := procedure begin X := 5; end;
  I := inherited BX;
end;

class procedure TFooHelper.HCM;
var I: Integer;
begin
  X := 1;
  I := BP;
end;

class procedure TGen<T>.GCM;
var V: T;
begin
  V := GX;
end;

var
  I: Integer; C: TFooClass;
begin
  C := TFoo;
  I := C.X;
  I := C.BP;
  I := TRec.X;
  I := TRec.P;
  I := TFoo.BX;
  I := TFoo.BP;
  I := TGen<Integer>.GX;
  Writeln(I);
end.
