program ProceduralOrdinalCasts;
{ A plain procedural value cast to an ordinal, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: A Plain Procedural Value
  Cast to an Ordinal as Its Code"): the code it holds, its routine's address, equal to the ordinal of @Routine and of the
  Pointer @Routine gives, of a function's result (GetProc, GetProc(), a class function's, a procedural value's call
  GP(), and GP of a function's procedural value, which is called), of procedural types without and with parameters,
  cut to an ordinal of each size (NativeInt, NativeUInt, Int64, Integer, Cardinal, Word, Byte), 0 for nil, and given
  back to the type (TProc0(M)), which calls the routine and whose @ is the ordinal again. A procedural variable, field, element or pointer's target itself is called there, E2089 for a
  procedure's and E2035 for one of parameters (the corpus's ProceduralOrdinalCastErrors). }
type
  TProc0 = procedure;
  TProc1 = procedure(X: Integer);
  TFunc1 = function(X: Integer): Integer;
  TGetProc = function: TProc0;
  TFoo = class
    class function CGetP: TProc0;
  end;

procedure Show; begin WriteLn('Show') end;
procedure Other; begin WriteLn('Other') end;
procedure ShowX(X: Integer); begin WriteLn('ShowX ', X) end;
function Twice(X: Integer): Integer; begin Result := X * 2 end;

var
  Which: Integer;

function GetProc: TProc0;
begin
  if Which = 0 then Result := Show else if Which = 1 then Result := Other else Result := nil;
end;

function GetProc1: TProc1; begin Result := ShowX; end;
function GetF1: TFunc1; begin Result := Twice; end;
class function TFoo.CGetP: TProc0; begin Result := Show; end;

var
  N, M: NativeInt;
  U: NativeUInt;
  I64: Int64;
  I: Integer;
  C: Cardinal;
  W: Word;
  B: Byte;
  Ptr: Pointer;
  GP: TGetProc;
  P: TProc0;

begin
  Which := 0;
  N := NativeInt(GetProc);
  WriteLn(N = NativeInt(@Show), ' ', N = NativeInt(@Other));
  WriteLn(NativeInt(GetProc()) = NativeInt(@Show));
  Which := 1;
  WriteLn(NativeInt(GetProc) = NativeInt(@Other));
  WriteLn(NativeInt(GetProc1) = NativeInt(@ShowX), ' ', NativeInt(GetF1) = NativeInt(@Twice));
  WriteLn(NativeInt(TFoo.CGetP) = NativeInt(@Show), ' ', NativeInt(TFoo.CGetP()) = NativeInt(@Show));
  GP := GetProc;
  WriteLn(NativeInt(GP()) = NativeInt(@Other), ' ', NativeInt(GP) = NativeInt(@Other));
  Which := 0;
  U := NativeUInt(GetProc);
  WriteLn(U = NativeUInt(@Show));
  I64 := Int64(GetProc);
  WriteLn(I64 = Int64(@Show));
  WriteLn(Pointer(NativeInt(GetProc)) = @Show);
  I := Integer(GetProc);
  WriteLn(I = Integer(NativeInt(@Show)));
  C := Cardinal(GetProc);
  WriteLn(C = Cardinal(NativeInt(@Show)));
  W := Word(GetProc);
  WriteLn(W = Word(NativeInt(@Show)));
  B := Byte(GetProc);
  WriteLn(B = Byte(NativeInt(@Show)));
  Which := 2;
  WriteLn(NativeInt(GetProc), ' ', Integer(GetProc), ' ', Byte(GetProc));
  WriteLn(Boolean(GetProc));
  Which := 0;
  M := NativeInt(GetProc);
  TProc0(M)();
  TProc0(NativeInt(GetProc))();
  P := TProc0(M);
  P();
  WriteLn(NativeInt(@P) = M);
  Ptr := @Show;
  WriteLn(NativeInt(GetProc) = NativeInt(Ptr));
  WriteLn(Int64(GetProc) - Int64(@Show));
  Which := 1;
  P := GetProc();
  WriteLn(NativeInt(GetProc) = NativeInt(@P));
end.

(* Output:
TRUE FALSE
TRUE
TRUE
TRUE TRUE
TRUE TRUE
TRUE TRUE
TRUE
TRUE
TRUE
TRUE
TRUE
TRUE
TRUE
0 0 0
FALSE
Show
Show
Show
TRUE
TRUE
0
TRUE
*)
