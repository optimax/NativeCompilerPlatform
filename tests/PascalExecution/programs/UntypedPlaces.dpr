program UntypedPlaces;
{ Pointer(A) of a dynamic array and the places Move and FillChar take (TO-DO-PAS "Native Pascal: Finalization Sections,
  ParamStr and Untyped Places"), as Delphi's: Pointer(A) its first element's address, nil for an empty array, also of a
  function's result; a string's character as Move's source, and as its destination, the string then made its own
  first, so that another holding it keeps its characters, an index outside it raising ERangeError; an untyped parameter
  passed on to Move and FillChar. }
uses
  SysUtils;

type
  TBytes4 = array[0..3] of Byte;
  TInts = array of Integer;

var
  A, Empty: TInts;
  S, T: string;
  B: TBytes4;
  P: PInteger;

procedure Clear(var Buffer; Count: Integer);
begin
  FillChar(Buffer, Count, 7);
end;

procedure Copy4(const Source; var Dest);
begin
  Move(Source, Dest, 4);
end;

function Make: TInts;
begin
  SetLength(Result, 2);
  Result[0] := 11;
end;

procedure Overwrite(var Text: string; At: Integer);
begin
  Move(PChar('XY')^, Text[At], 2 * SizeOf(Char));
end;

begin
  WriteLn(Pointer(A) = nil);
  SetLength(Empty, 0);
  WriteLn(Pointer(Empty) = nil);
  SetLength(A, 3);
  A[1] := 42;
  P := Pointer(A);
  Inc(P);
  WriteLn(P^);
  WriteLn(PInteger(Pointer(Make))^);
  S := 'abc';
  S := S + 'def';
  T := S;
  Move(PChar('XY')^, S[2], 2 * SizeOf(Char));
  WriteLn(S, ' ', T);
  T := S;
  Overwrite(S, 5);
  WriteLn(S, ' ', T);
  Move(S[4], B, 4);
  WriteLn(B[0], ' ', B[2]);
  Clear(B, 2);
  WriteLn(B[0], ' ', B[1], ' ', B[2]);
  Copy4(B, A[0]);
  WriteLn(A[0] and $FFFF);
  try
    (* An index outside the string under $R+ (TO-DO-PAS "Native Pascal: String and Dynamic Array Indexes Checked Only Under
      {$R+}, as dcc64"). *)
{$R+}
    Move(PChar('XY')^, S[7], 2 * SizeOf(Char));
{$R-}
  except
    on E: ERangeError do
      WriteLn(E.ClassName);
  end;
end.

(* Output:
TRUE
TRUE
42
11
aXYdef abcdef
aXYdXY aXYdef
100 88
7 7 88
1799
ERangeError
*)
