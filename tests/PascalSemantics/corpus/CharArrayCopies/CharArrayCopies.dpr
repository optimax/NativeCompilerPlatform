program CharArrayCopies;

{ Copy of an array of characters of one index, as dcc64 37.0 types and reports it (TO-DO-PAS "Native Pascal: Copy of an
  Array of Characters"): of an array of Char a string, of an array of AnsiChar (a distinct type of AnsiChar's too) an
  AnsiString, whatever the array's bounds; E2035 for Copy(F) alone, E2008 for an array of two indexes or of another
  element type and for an index that is no integer. }

{$APPTYPE CONSOLE}

type
  TE = (eA, eB);
  TMyAnsi = type AnsiChar;
  TLow = 'a'..'z';

const
  K: array[1..3] of Char = 'abc';
  KA: array[1..3] of AnsiChar = 'xyz';

var
  F1: array[1..4] of Char;
  F0: array[0..3] of Char;
  FE: array[TE] of Char;
  PF: packed array[1..4] of Char;
  L1: array[1..3] of TLow;
  A1: array[1..4] of AnsiChar;
  A0: array[0..3] of AnsiChar;
  MA: array[1..3] of TMyAnsi;
  Sq: array[0..1, 0..1] of AnsiChar;
  IA: array[1..4] of Integer;
  BA: array[1..4] of Byte;
  S: string;
  AStr: AnsiString;
  RB: RawByteString;
  WS: WideString;
  SS: ShortString;
  S5: string[5];
  I: Integer;
  V: Variant;
  P: PChar;

procedure Which(const X: string); overload; begin end;
procedure Which(const X: AnsiString); overload; begin end;

begin
  S := Copy(F1, 1, 2);
  S := Copy(F0, 1, 2);
  S := Copy(FE, 1, 2);
  S := Copy(PF, 1, 2);
  S := Copy(L1, 1, 2);
  S := Copy(K, 1, 2);
  S := Copy(F1, 1);
  AStr := Copy(A1, 1, 2);
  AStr := Copy(A0, 1);
  AStr := Copy(KA, 1, 2);
  RB := Copy(A1, 1, 2);
  WS := Copy(F1, 1, 2);
  SS := Copy(A1, 1, 2);
  S5 := Copy(A1, 1, 2);
  V := Copy(A1, 1, 2);
  V := Copy(F1, 1, 2);
  Which(Copy(A1, 1, 2));
  Which(Copy(F1, 1, 2));
  I := Length(Copy(A1, 1, 2));
  I := Copy(F1, 1, 2);
  I := Copy(F0, 1);
  I := Copy(L1, 1, 2);
  I := Copy(A1, 1, 2);
  I := Copy(A0, 1);
  I := Copy(MA, 1, 2);
  P := Copy(F1, 1, 2);
  S := Copy(F1);
  AStr := Copy(A1);
  S := Copy(Sq, 1, 2);
  S := Copy(IA, 1, 2);
  S := Copy(BA, 1, 2);
  S := Copy(F1, 'a', 2);
  AStr := Copy(A1, 1, 2.5);
end.
