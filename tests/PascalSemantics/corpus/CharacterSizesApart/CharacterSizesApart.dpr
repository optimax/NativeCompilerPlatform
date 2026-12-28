program CharacterSizesApart;

{ A Char that is no constant given to an AnsiChar, and an AnsiChar to a Char, as dcc64 37.0 refuses them (TO-DO-PAS
  "Native Pascal: E2010 for a Char Variable Given to an AnsiChar"): E2010 for a variable, a typed constant, a field, an
  element, a function's result, a string's character, Chr, Succ and UpCase of one, assigned, as Result or Exit's value,
  an argument, a for loop's bound, an element of a bracketed list for an array of AnsiChar and an index of an array of
  an AnsiChar index; E2250 among overloads, of which O(C) takes a string's; E2015 for the two compared. A constant
  converts, an AnsiChar indexes an array of a Char index, and a typecast converts. }

{$APPTYPE CONSOLE}

const
  LA = AnsiChar('a');
  LZ = AnsiChar('z');

type
  TChars = 'a'..'z';
  TAnsiChars = LA..LZ;
  TRec = record
    F: Char;
  end;
  TAnsiArray = array of AnsiChar;

const
  K = 'x';
  KC = Char('y');
  KW: Char = 'w';
  KA: AnsiChar = 'v';

function GetC: Char;
begin
  Result := 'q';
end;

function ResultOf(C: Char): AnsiChar;
begin
  Result := C;
end;

function ExitOf(C: Char): AnsiChar;
begin
  Exit(C);
end;

procedure TakeA(A: AnsiChar);
begin
end;

procedure TakeOpen(const A: array of AnsiChar);
begin
end;

procedure O1(A: AnsiChar); overload;
begin
end;

procedure O1(I: Integer); overload;
begin
end;

procedure O2(A: AnsiChar); overload;
begin
  Writeln('O2 AnsiChar');
end;

procedure O2(const S: string); overload;
begin
  Writeln('O2 string');
end;

var
  A: AnsiChar;
  C: Char;
  W: WideChar;
  I: Integer;
  Sub: TChars;
  ASub: TAnsiChars;
  R: TRec;
  Arr: array[0..1] of Char;
  S: string;
  AnsiS: AnsiString;
  DA: TAnsiArray;
  ArrA: array[AnsiChar] of Integer;
  ArrC: array[Char] of Byte;
  B: Boolean;
begin
  C := 'c'; W := 'w'; I := 65; S := 'abc'; AnsiS := 'def'; Sub := 'b'; R.F := 'f'; Arr[0] := 'g';
  A := C;
  A := KW;
  A := W;
  A := Sub;
  A := R.F;
  A := Arr[0];
  A := GetC;
  A := S[1];
  A := Chr(I);
  A := Succ(C);
  A := UpCase(C);
  C := A;
  C := KA;
  C := AnsiS[1];
  ASub := C;
  TakeA(C);
  TakeA(KW);
  O1(C);
  O2(C);
  DA := [C];
  TakeOpen([C]);
  ArrA[C] := 1;
  ArrC[A] := 2;
  for A := C to 'z' do
    Writeln(A);
  B := A = C;
  B := C < A;
  B := A <> KW;
  A := K;
  A := KC;
  A := Chr(65);
  A := AnsiChar(C);
  C := Char(A);
  B := A = 'x';
  B := C = AnsiChar('x');
  TakeA(K);
  O2(K);
  Writeln(A, C, B, ASub, ResultOf(C), ExitOf(C), Length(DA), ArrA[A], ArrC[C]);
end.
