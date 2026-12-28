program IsAsPrecedenceErrors;
{ is and as read with dcc64 37.0's precedence where that leaves an operator without an operand it applies to (E2015):
  is takes the type after it alone and its left operand is everything before it at a higher precedence (B and O is TFoo
  is (B and O) is TFoo), as is multiplicative (B and O as TFoo = F is (B and O) as TFoo = F); and a class's name as a
  value beside an operator, which dcc64 takes only where it compares it with a class reference, nil or a pointer, at
  dcc64's lines (TO-DO-PAS "Aster: is Beside and as dcc64 Reads It"). }

{$APPTYPE CONSOLE}

type
  TFoo = class end;
  TBar = class(TFoo) end;
  TFooClass = class of TFoo;

var
  O: TObject; B, C: Boolean; F: TFoo; I: Integer; P: Pointer; R: TFooClass; V: Variant;

begin
  O := TBar.Create; B := True; C := False; I := 1; F := TFoo(O);
  WriteLn(B and O is TFoo);
  WriteLn(C or O is TFoo);
  WriteLn(B xor O is TFoo);
  WriteLn(not O is TFoo);
  WriteLn(B = O is TFoo);
  WriteLn(O is TFoo and O is TBar);
  WriteLn(B and not O is TFoo);
  WriteLn(I = 1 and O is TFoo);
  WriteLn(B or O as TFoo = F);
  WriteLn(O as TFoo = F and B);
  B := TFoo and B;
  B := B and TFoo;
  B := TFoo or B;
  B := TFoo xor B;
  B := not TFoo;
  I := TFoo + 1;
  I := 1 + TFoo;
  I := TFoo * 2;
  I := TFoo div 2;
  I := -TFoo;
  B := TFoo = nil;
  B := TFoo = R;
  B := TFoo <> TFoo;
  B := TFoo < R;
  B := TFoo in [];
  I := TFoo shl 1;
  P := TFoo;
  I := TFoo mod 2;
  B := TFoo > nil;
  V := TFoo;
  V := TFoo + V;
end.
