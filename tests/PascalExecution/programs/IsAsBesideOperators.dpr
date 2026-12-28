program IsAsBesideOperators;
{ is and as beside and, or, xor, not and the comparisons, read with dcc64 37.0's precedence (TO-DO-PAS "Aster: is Beside
  and as dcc64 Reads It"): is takes the type after it alone, and its result is the left operand of what follows, at
  any precedence (O is TFoo and B is (O is TFoo) and B, O is TFoo = B is (O is TFoo) = B); as is multiplicative, the
  type after it alone too (F = O as TFoo is F = (O as TFoo)); the VCL writes Control is TToolButton and B. Each line:
  its number and the value. The output is dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TFoo = class end;
  TBar = class(TFoo) end;
  TBaz = class end;

var
  O, Other: TObject;
  B, C: Boolean;
  F: TFoo;
  Count: Integer;

function Counted(Value: Boolean): Boolean;
begin
  Inc(Count);
  Result := Value;
end;

begin
  O := TBar.Create;
  Other := TBaz.Create;
  B := True;
  C := False;
  F := TFoo(O);
  WriteLn(1, ' ', O is TFoo and B, ' ', Other is TFoo and B, ' ', O is TFoo and C);
  WriteLn(2, ' ', O is TFoo or C, ' ', Other is TFoo or C, ' ', Other is TFoo or B);
  WriteLn(3, ' ', O is TFoo xor B, ' ', Other is TFoo xor B);
  WriteLn(4, ' ', O is TFoo = B, ' ', Other is TFoo = B, ' ', O is TFoo <> C);
  WriteLn(5, ' ', O is TFoo and not C, ' ', not (O is TFoo) and B);
  WriteLn(6, ' ', O is not TFoo and B, ' ', Other is not TFoo and B);
  WriteLn(7, ' ', O is TFoo in [True], ' ', Other is TBar in [True]);
  WriteLn(8, ' ', O is TFoo and (O is TBar), ' ', (O is TBaz) or (Other is TBaz) and B);
  WriteLn(9, ' ', O as TFoo = F, ' ', F = O as TFoo, ' ', F <> O as TFoo);
  WriteLn(10, ' ', O as TFoo is TBar, ' ', (O as TFoo).ClassName);
  Count := 0;
  if O is TBar and Counted(True) then WriteLn(11, ' taken ', Count);
  if Other is TBar and Counted(True) then WriteLn(11, ' not taken') else WriteLn(11, ' skipped ', Count);
  O.Free;
  Other.Free;
end.

(* Output:
1 TRUE FALSE FALSE
2 TRUE FALSE TRUE
3 FALSE TRUE
4 TRUE FALSE TRUE
5 TRUE FALSE
6 FALSE TRUE
7 TRUE FALSE
8 TRUE TRUE
9 TRUE TRUE FALSE
10 TRUE TBar
11 taken 1
11 skipped 1
*)
