program NativeIntLengths;
{ Length and High of a dynamic array and of an open array as NativeInts (TO-DO-PAS "Native Pascal: A Dynamic Array's
  Length and High as NativeInt"), as dcc64 37.0 types them: a variant of either an Int64 (20), the Int64 overload taken
  before the Integer one, a vtInt64 in an array of const, SizeOf 8, Length(D) + I and Length(D) * 2 Int64s, so that
  Length(D) * 2 + W * W widens W * W unsigned; Low(D), a long string's Length and High and a static array's Integers; a
  short string's Length a Byte (varByte, 17, the Byte overload), its High an untyped constant (varByte); an array of
  const's Length and High NativeInts too. }

{$APPTYPE CONSOLE}

uses System.Variants;

procedure P(X: Integer); overload; begin Writeln('Integer ', X); end;
procedure P(X: Int64); overload; begin Writeln('Int64 ', X); end;

procedure Q(X: Integer); overload; begin Writeln('Q Integer ', X); end;
procedure Q(X: Cardinal); overload; begin Writeln('Q Cardinal ', X); end;

procedure R(X: Byte); overload; begin Writeln('R Byte ', X); end;
procedure R(X: ShortInt); overload; begin Writeln('R ShortInt ', X); end;
procedure R(X: Integer); overload; begin Writeln('R Integer ', X); end;

procedure Kinds(const Args: array of const);
var
  I: Integer;
  V: Variant;
begin
  for I := 0 to High(Args) do
  begin
    if I > 0 then Write(' ');
    Write(Args[I].VType);
  end;
  V := Length(Args);
  Writeln(' / ', VarType(V), ' ', SizeOf(High(Args)));
end;

procedure OpenLen(const A: array of Integer);
var
  V: Variant;
begin
  V := Length(A); Write(VarType(V), ' ');
  V := High(A); Writeln(VarType(V));
  P(Length(A));
  P(High(A));
  Kinds([Length(A), High(A)]);
end;

type
  TStatic = array[0..4] of Integer;

var
  D: array of Integer;
  S: string;
  A: AnsiString;
  SS: ShortString;
  ST: TStatic;
  V: Variant;
  I: Integer;
  W: Word;
  N: Int64;
begin
  SetLength(D, 3);
  S := 'abcd';
  A := 'ab';
  SS := 'xyz';
  ST[0] := 1;
  I := -5;
  W := 65535;
  V := Length(D); Write(VarType(V), ' ');
  V := High(D); Write(VarType(V), ' ');
  V := Low(D); Write(VarType(V), ' ');
  V := Length(S); Write(VarType(V), ' ');
  V := High(S); Write(VarType(V), ' ');
  V := Length(A); Write(VarType(V), ' ');
  V := Length(SS); Write(VarType(V), ' ');
  V := High(SS); Write(VarType(V), ' ');
  V := Length(ST); Write(VarType(V), ' ');
  V := High(ST); Write(VarType(V), ' ');
  V := Length(D) + I; Write(VarType(V), ' ');
  V := Length(D) * 2; Write(VarType(V), ' ');
  V := Length(S) + I; Writeln(VarType(V));
  P(Length(D));
  P(High(D));
  P(Length(S));
  P(Length(ST));
  P(Length(D) + I);
  Q(Length(S));
  R(Length(SS));
  Kinds([Length(D), High(D), Length(S), Length(A), Length(SS), Length(ST), High(ST), Length(D) + I, Length(S) + I]);
  OpenLen([1, 2, 3]);
  Writeln(Length(D) * 2 + W * W);
  N := Length(D) - 4;
  Writeln(N);
  Writeln(Length(D) - 4 < 0, ' ', High(D) - Length(D), ' ', ST[0]);
  Writeln(SizeOf(Length(D)), ' ', SizeOf(High(D)), ' ', SizeOf(Length(S)), ' ', SizeOf(Length(SS)));
  for I := Low(D) to High(D) do D[I] := I * 10;
  Writeln(D[High(D)], ' ', Length(Copy(D, 1, 2)));
end.

(* Output:
20 20 3 3 3 3 17 17 3 17 20 20 3
Int64 3
Int64 2
Integer 4
Integer 5
Int64 -2
Q Integer 4
R Byte 3
16 16 0 0 0 0 0 16 0 / 20 8
20 20
Int64 3
Int64 2
16 16 / 20 8
4294836231
-1
TRUE -1 1
8 8 4 1
20 2
*)
