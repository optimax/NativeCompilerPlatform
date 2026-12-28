program LowAndHighBounds;

{ Low and High as dcc64 37.0 folds and types them (TO-DO-PAS "Native Pascal: Low and High Typed and Checked as dcc64's"):
  Low of an open array, an array of const, a dynamic array and a long string, and Low and High of a dynamic array type,
  are constants (0, 1, and -1 for High of the type), which overloads rank by their values as they rank Low and High of an
  integer type or value (Low(B) of a Byte a ShortInt 0, High(W) of a Word a Word); High of a dynamic array or an open
  array is an Int64, High of a long string an Integer. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TA = array of Integer;
  TS = array[3..7] of Byte;
  TSmall = 1..10;

procedure Show(const What: string; X: Int64); overload;
begin
  WriteLn(What, ' Int64 ', X);
end;

procedure Show(const What: string; X: UInt64); overload;
begin
  WriteLn(What, ' UInt64 ', X);
end;

procedure Show(const What: string; X: Integer); overload;
begin
  WriteLn(What, ' Integer ', X);
end;

procedure Show(const What: string; X: Cardinal); overload;
begin
  WriteLn(What, ' Cardinal ', X);
end;

procedure Show(const What: string; X: Byte); overload;
begin
  WriteLn(What, ' Byte ', X);
end;

procedure Show(const What: string; X: Word); overload;
begin
  WriteLn(What, ' Word ', X);
end;

procedure Show(const What: string; X: ShortInt); overload;
begin
  WriteLn(What, ' ShortInt ', X);
end;

procedure Opens(const OA: array of Integer; const AC: array of const);
begin
  Show('Low(OA)', Low(OA));
  Show('High(OA)', High(OA));
  Show('Low(AC)', Low(AC));
  Show('High(AC)', High(AC));
end;

var
  DA: TA;
  SA: TS;
  S: string;
  B: Byte;
  I64: Int64;
  W: Word;

begin
  SetLength(DA, 3);
  S := 'abcd';
  Opens([1, 2, 3], [1, 'a']);
  Show('Low(DA)', Low(DA));
  Show('High(DA)', High(DA));
  Show('Low(TA)', Low(TA));
  Show('High(TA)', High(TA));
  Show('Low(SA)', Low(SA));
  Show('High(SA)', High(SA));
  Show('Low(S)', Low(S));
  Show('Low(string)', Low(string));
  Show('Low(AnsiString)', Low(AnsiString));
  Show('High(ShortString)', High(ShortString));
  Show('High(S)', High(S));
  Show('Low(B)', Low(B));
  Show('High(B)', High(B));
  Show('High(W)', High(W));
  Show('High(TSmall)', High(TSmall));
  Show('High(I64)', High(I64));
  Show('High(ShortInt)', High(ShortInt));
  WriteLn(SizeOf(High(TA)), ' ', SizeOf(Low(TA)), ' ', SizeOf(High(DA)), ' ', SizeOf(Low(DA)));
end.

(* Output:
Low(OA) ShortInt 0
High(OA) Int64 2
Low(AC) ShortInt 0
High(AC) Int64 1
Low(DA) ShortInt 0
High(DA) Int64 2
Low(TA) ShortInt 0
High(TA) ShortInt -1
Low(SA) ShortInt 3
High(SA) ShortInt 7
Low(S) ShortInt 1
Low(string) ShortInt 1
Low(AnsiString) ShortInt 1
High(ShortString) Byte 255
High(S) Integer 4
Low(B) ShortInt 0
High(B) Byte 255
High(W) Word 65535
High(TSmall) ShortInt 10
High(I64) Int64 9223372036854775807
High(ShortInt) ShortInt 127
4 4 8 4
*)
