program UnnamedTypeNames;

{ Types that have no name of their own named in E2010 as dcc64 37.0 names them (TO-DO-PAS "Native Pascal: Unnamed Types
  Named in E2010 as dcc64 Names Them"): a typed pointer 'Pointer', a dynamic array 'array of' its element's name, a
  static array 'array[Low..High] of' it, each index of several in an array of its own, its bounds the ordinal values
  of the index type's first and last ones in 32 bits and an array of a last one below zero 'array of'; a short string
  'ShortString' and a procedural type 'Procedure' or 'Procedure of object'; an open array 'array of' its element's
  name, an array of const 'array of TVarRec'; in E2014 too. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TRec = record X: Integer; end;
  TObj = class end;

var
  R: TRec;
  O: TObj;
  I: Integer;
  F2: procedure(X: Integer);
  F3: procedure of object;
  F5: function(X: Integer): Integer;
  S2: ShortString;
  A1: array[0..1] of array of Integer;
  A2: array[0..1] of TObj;
  A3: array[0..1] of ^Integer;
  A4: array of ^Integer;
  A5: array[0..1] of set of Byte;
  A6: array of procedure;
  A7: array[Low(Int64)..Low(Int64) + 1] of Byte;
  A8: array[High(Word) - 1..High(Word)] of Word;
  A9: array of NativeUInt;
  A10: array[0..1] of IntPtr;
  A11: array[0..1] of WideChar;
  A12: array[0..1] of UnicodeString;
  A13: array[0..1] of Extended;
  A14: array[5000000000..5000000001] of Byte;
  A15: array[2147483646..2147483647] of Byte;
  A16: array[4294967294..4294967295] of Byte;
  A17: array[0..1] of string[5];
  A18: array of string[5];
  A19: array[0..1, Boolean, 'a'..'b'] of Integer;
  A20: array[-1..0] of Byte;
  A21: array[-2..5] of Byte;
  A22: array[-1..-1] of Byte;
  A23: array[2147483648..2147483649] of Byte;
  A24: array[-2147483649..-2147483648] of Byte;
  A25: array[-4294967296..-4294967295] of Byte;
  A26: array[4294967295..4294967296] of Byte;
  A27: array[9223372036854775806..9223372036854775807] of Byte;
  P1: ^NativeInt;
  P2: ^Byte;
  A28: array[0..1] of PChar;

procedure Opens(const A: array of NativeInt; const B: array of const; var C: array of PChar);
var
  Q: TRec;
begin
  Q := A;
  Q := B;
  Q := C;
end;

begin
  R := P1;
  R := F5;
  R := S2;
  R := A1;
  R := A2;
  R := A3;
  R := A4;
  R := A5;
  R := A6;
  R := A7;
  R := A8;
  R := A9;
  R := A10;
  R := A11;
  R := A12;
  R := A13;
  R := A14;
  R := A15;
  R := A16;
  R := A17;
  R := A18;
  R := A19;
  R := A20;
  R := A21;
  R := A22;
  R := A23;
  R := A24;
  R := A25;
  R := A26;
  R := A27;
  O := P2;
  I := P2;
  P2 := O;
  P2 := 1.5;
  P2 := R;
  P2 := 'abc';
  F2 := R;
  F3 := R;
  F5 := R;
  A4 := R;
  R := A28;
  (A28);
  (A9);
  (P1);
  (S2);
  A28;
  P1;
  R := @R;
  R := @Opens;
end.
