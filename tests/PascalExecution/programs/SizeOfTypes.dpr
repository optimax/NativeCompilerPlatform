program SizeOfTypes;

{ SizeOf's value as dcc64 37.0 types it (TO-DO-PAS "Native Pascal: SizeOf's Type as dcc64's"): converted to a variant it
  is a Cardinal (varLongWord), parenthesized or named by a constant declared as one too, where a literal of its value is
  a Byte; overloads take it by its value, as a literal (Integer before Cardinal and Int64, ShortInt before Byte, Word
  before Cardinal, NativeInt before NativeUInt), arithmetic with an Integer is an Integer's, High of it is High(Integer),
  and folded with another constant it is an untyped constant of its value's kind. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Variants;

type
  TRec = record
    A: Int64;
    B: Byte;
  end;

const
  K = SizeOf(Integer);

procedure P(X: Integer); overload;
begin
  WriteLn('Integer ', X);
end;

procedure P(X: Cardinal); overload;
begin
  WriteLn('Cardinal ', X);
end;

procedure P(X: Int64); overload;
begin
  WriteLn('Int64 ', X);
end;

procedure Q(X: Integer); overload;
begin
  WriteLn('Q Integer ', X);
end;

procedure Q(X: Int64); overload;
begin
  WriteLn('Q Int64 ', X);
end;

procedure R(X: ShortInt); overload;
begin
  WriteLn('R ShortInt ', X);
end;

procedure R(X: Byte); overload;
begin
  WriteLn('R Byte ', X);
end;

procedure S(X: Word); overload;
begin
  WriteLn('S Word ', X);
end;

procedure S(X: Cardinal); overload;
begin
  WriteLn('S Cardinal ', X);
end;

procedure U(X: NativeInt); overload;
begin
  WriteLn('U NativeInt ', X);
end;

procedure U(X: NativeUInt); overload;
begin
  WriteLn('U NativeUInt ', X);
end;

procedure Show(const Title: string; const V: Variant);
begin
  WriteLn(Title, ': ', VarTypeAsText(VarType(V)), ' ', VarToStr(V));
end;

var
  V: Variant;
  I: Integer;
  R1: TRec;
  Arr: array[0..9] of Word;
  Str: string;
begin
  I := -1;
  R1.A := 0;
  Arr[0] := 0;
  Str := '';
  V := SizeOf(Integer);
  Show('SizeOf(Integer)', V);
  V := SizeOf(I);
  Show('SizeOf(I)', V);
  V := SizeOf(TRec);
  Show('SizeOf(TRec)', V);
  V := SizeOf(R1);
  Show('SizeOf(R1)', V);
  V := SizeOf(Arr);
  Show('SizeOf(Arr)', V);
  V := SizeOf(Str);
  Show('SizeOf(Str)', V);
  Show('(SizeOf(Integer))', (SizeOf(Integer)));
  Show('K', K);
  V := 4;
  Show('4', V);
  Show('SizeOf(Integer) * 2', SizeOf(Integer) * 2);
  Show('SizeOf(Integer) - 8', SizeOf(Integer) - 8);
  Show('SizeOf(Integer) + I', SizeOf(Integer) + I);
  Show('K + I', K + I);
  P(SizeOf(Integer));
  P(SizeOf(I));
  P(SizeOf(TRec));
  P(K);
  Q(SizeOf(Integer));
  R(SizeOf(Integer));
  S(SizeOf(Integer));
  U(SizeOf(Integer));
  P(SizeOf(Integer) - 8);
  P(SizeOf(Integer) + I);
  WriteLn(SizeOf(Integer) - 8);
  WriteLn(High(SizeOf(Integer)));
end.

(* Output:
SizeOf(Integer): Cardinal 4
SizeOf(I): Cardinal 4
SizeOf(TRec): Cardinal 16
SizeOf(R1): Cardinal 16
SizeOf(Arr): Cardinal 20
SizeOf(Str): Cardinal 8
(SizeOf(Integer)): Cardinal 4
K: Cardinal 4
4: Byte 4
SizeOf(Integer) * 2: Byte 8
SizeOf(Integer) - 8: ShortInt -4
SizeOf(Integer) + I: Integer 3
K + I: Integer 3
Integer 4
Integer 4
Integer 16
Integer 4
Q Integer 4
R ShortInt 4
S Word 4
U NativeInt 4
Integer -4
Integer 3
-4
2147483647
*)
