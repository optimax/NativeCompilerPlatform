program UInt64Overloads;

{ A UInt64 among overloads, as dcc64 37.0 chooses it (TO-DO-PAS "Native Pascal: UInt64 Among Overloads"): it holds an
  integer constant of a type of fewer than 8 bytes, an untyped one within an Integer's values, a negative one too, which
  it takes cut to its 64 bits (W1012), where an Int64's negative constant is beyond it; beside a real, an integer constant
  to the integer type first where the other argument loses values to both. dcc64 37.0 prints the same. }

{$APPTYPE CONSOLE}

procedure BU(A, B: Byte); overload; begin WriteLn('BU Byte ', A, ' ', B) end;
procedure BU(A, B: UInt64); overload; begin WriteLn('BU UInt64 ', A, ' ', B) end;
procedure CU(A, B: Cardinal); overload; begin WriteLn('CU Cardinal ', A, ' ', B) end;
procedure CU(A, B: UInt64); overload; begin WriteLn('CU UInt64 ', A, ' ', B) end;
procedure UD(A: UInt64); overload; begin WriteLn('UD UInt64 ', A) end;
procedure UD(A: Double); overload; begin WriteLn('UD Double ', A:0:1) end;
procedure UV(A: UInt64); overload; begin WriteLn('UV UInt64 ', A) end;
procedure UV(A: Variant); overload; begin WriteLn('UV Variant ', Integer(A)) end;
procedure UC(A: UInt64); overload; begin WriteLn('UC UInt64 ', A) end;
procedure UC(A: Comp); overload; begin WriteLn('UC Comp ', A:0:1) end;
procedure UD2(A, B: UInt64); overload; begin WriteLn('UD2 UInt64 ', A, ' ', B) end;
procedure UD2(A, B: Double); overload; begin WriteLn('UD2 Double ', A:0:1, ' ', B:0:1) end;
procedure ID2(A, B: Int64); overload; begin WriteLn('ID2 Int64 ', A, ' ', B) end;
procedure ID2(A, B: Double); overload; begin WriteLn('ID2 Double ', A:0:1, ' ', B:0:1) end;

var
  I64: Int64;
  U64: UInt64;
  I: Integer;
begin
  I64 := -1;
  U64 := 7;
  I := -2;
  BU(-3, 5);
  CU(-3, 5);
  UD(-3);
  UD(Integer(-3));
  UD(ShortInt(-3));
  UD(Int64(-3));
  UD(-2147483648);
  UD(-2147483649);
  UD(3);
  UV(-3);
  UC(-3);
  UD2(-3, 5);
  UD2(I64, 5);
  UD2(5, I64);
  UD2(Int64(-3), 5);
  UD2(Int64(-3), I);
  UD2(Int64(-3), I64);
  UD2(-3, U64);
  ID2(-3, U64);
  ID2(U64, 5);
end.

(* Output:
BU UInt64 18446744073709551613 5
CU UInt64 18446744073709551613 5
UD UInt64 18446744073709551613
UD UInt64 18446744073709551613
UD UInt64 18446744073709551613
UD Double -3.0
UD UInt64 18446744071562067968
UD Double -2147483649.0
UD UInt64 3
UV UInt64 18446744073709551613
UC UInt64 18446744073709551613
UD2 UInt64 18446744073709551613 5
UD2 UInt64 18446744073709551615 5
UD2 UInt64 5 18446744073709551615
UD2 UInt64 18446744073709551613 5
UD2 UInt64 18446744073709551613 18446744073709551614
UD2 Double -3.0 -1.0
UD2 UInt64 18446744073709551613 7
ID2 Int64 -3 7
ID2 Int64 7 5
*)
