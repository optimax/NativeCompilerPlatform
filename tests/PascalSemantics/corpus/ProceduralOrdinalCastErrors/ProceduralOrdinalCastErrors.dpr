program ProceduralOrdinalCastErrors;

{ A plain procedural value cast to an ordinal, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: A Plain Procedural
  Value Cast to an Ordinal as Its Code"), on dcc64's lines: a variable, a parameter (by value, const and var), a field, an
  element and a pointer's target of a procedural type is called there, E2089 for a procedure's, E2035 for one of
  parameters, and so is a method's procedural result named through an object (O.GetP, O.GetP()), called again, a
  typecast as a statement too; a function's result (GetProc, GetProc(), a class function's, GP() and GP of a function's
  procedural value) is the value itself, cast. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TProc0 = procedure;
  TProc1 = procedure(X: Integer);
  TFunc1 = function(X: Integer): Integer;
  TGetProc = function: TProc0;
  PProc0 = ^TProc0;
  THolder = record
    Proc: TProc0;
    F1: TFunc1;
  end;
  TFoo = class
    function GetP: TProc0;
    class function CGetP: TProc0;
  end;

function TFoo.GetP: TProc0; begin Result := nil; end;
class function TFoo.CGetP: TProc0; begin Result := nil; end;
function GetProc: TProc0; begin Result := nil; end;
function GetProc1: TProc1; begin Result := nil; end;

var
  P: TProc0;
  P1: TProc1;
  F1: TFunc1;
  H: THolder;
  Arr: array[0..1] of TProc0;
  PP: PProc0;
  GP: TGetProc;
  O: TFoo;
  N: NativeInt;
  I: Integer;
  Ptr: Pointer;

procedure Param(P: TProc0; const C: TProc0; var V: TProc0);
begin
  N := NativeInt(P);
  N := NativeInt(C);
  N := NativeInt(V);
end;

begin
  N := NativeInt(P);
  I := Integer(P);
  Ptr := Pointer(P);
  N := NativeInt(P1);
  N := NativeInt(F1);
  N := NativeInt(H.Proc);
  N := NativeInt(H.F1);
  N := NativeInt(Arr[1]);
  N := NativeInt(PP^);
  N := NativeInt(GP);
  N := NativeInt(O.GetP);
  N := NativeInt(O.GetP());
  NativeInt(P);
  N := NativeInt(GetProc);
  N := NativeInt(GetProc());
  N := NativeInt(GetProc1);
  N := NativeInt(TFoo.CGetP);
  N := NativeInt(GP());
  I := Integer(GetProc);
  Ptr := Pointer(GetProc);
end.
