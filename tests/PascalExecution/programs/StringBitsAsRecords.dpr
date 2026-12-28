program StringBitsAsRecords;
{ A long string's or a dynamic array's bits read as a record or a static array of its size, 8 bytes, and back, as dcc64
  37.0 reads and writes them (TO-DO-PAS "Native Pascal: A String's Bits Read as a Record"): TPtrRec(S) is the data's
  address, Pointer(S), nil for ''; TPair(S) and TBytes8(S) its halves and bytes; string(R) and TIntArray(R) the string or
  array whose data R addresses, read without counting it; TPtrRec(S) := R stores R's bits without counting, so does
  TPtrRec(S).P := nil, a field's write; string(R) := S and TIntArray(R) := D count them and release what R held. In a routine, a method, a unit's routine and the main
  block; AnsiString, RawByteString and WideString too. Its expected output is dcc64's. An interface's bits, 8 bytes in
  Delphi and 16 in Native Pascal (section 17), are E2089 in npas. }

{$APPTYPE CONSOLE}

uses
  StringBitsAsRecordsUnit;

type
  TPtrRec = record
    P: Pointer;
  end;
  TPair = record
    Lo, Hi: Integer;
  end;
  TBytes8 = array[0..7] of Byte;
  TPointers = array[0..0] of Pointer;
  TIntArray = array of Integer;

  THolder = class
    S: string;
    R: TPtrRec;
    procedure Swap;
  end;

procedure THolder.Swap;
begin
  R := TPtrRec(S);
  WriteLn('method read ', R.P = Pointer(S), ' ', PChar(R.P));
  TPtrRec(S).P := nil;
  WriteLn('method cleared "', S, '" ', string(R));
  string(R) := 'other';
  WriteLn('method counted ', string(R), ' ', Length(string(R)));
  string(R) := '';
end;

procedure Strings;
var
  S, T: string;
  R: TPtrRec;
  Pair: TPair;
  Bytes: TBytes8;
  Pointers: TPointers;
begin
  S := 'Hello';
  UniqueString(S);
  R := TPtrRec(S);
  WriteLn('record ', R.P = Pointer(S), ' ', PChar(R.P)^, ' field ', TPtrRec(S).P = Pointer(S));
  Pair := TPair(S);
  WriteLn('halves ', Pair.Lo = Integer(NativeInt(Pointer(S))), ' ', TPair(S).Hi = Integer(NativeInt(Pointer(S)) shr 32));
  Bytes := TBytes8(S);
  WriteLn('bytes ', Bytes[0] = Byte(NativeInt(Pointer(S))), ' ', TBytes8(S)[1] = Byte(NativeInt(Pointer(S)) shr 8));
  Pointers := TPointers(S);
  WriteLn('pointers ', Pointers[0] = Pointer(S));
  T := string(R);
  WriteLn('string of record ', T, ' ', Length(T), ' ', string(R), ' ', Length(string(R)));
  T := '';
  WriteLn('empty ', TPtrRec(T).P = nil);
  R.P := nil;
  WriteLn('nil "', string(R), '"');
  TPtrRec(T) := TPtrRec(S);
  WriteLn('written ', T, ' ', Pointer(T) = Pointer(S));
  TPtrRec(T).P := nil;
  WriteLn('field cleared "', T, '"');
  TPair(T) := TPair(S);
  WriteLn('pair written ', T);
  TBytes8(T)[0] := 0; TBytes8(T)[1] := 0; TBytes8(T)[2] := 0; TBytes8(T)[3] := 0;
  TBytes8(T)[4] := 0; TBytes8(T)[5] := 0; TBytes8(T)[6] := 0; TBytes8(T)[7] := 0;
  WriteLn('bytes cleared "', T, '"');
  string(R) := S;
  WriteLn('string place ', PChar(R.P), ' ', R.P = Pointer(S));
  string(R) := '';
  WriteLn('string place cleared ', R.P = nil);
end;

procedure Arrays;
var
  D, E: TIntArray;
  R: TPtrRec;
begin
  SetLength(D, 3);
  D[0] := 7;
  D[1] := 8;
  D[2] := 9;
  R := TPtrRec(D);
  WriteLn('array record ', R.P = Pointer(D), ' ', PInteger(R.P)^);
  E := TIntArray(R);
  WriteLn('array of record ', Length(E), ' ', E[2]);
  E := nil;
  R.P := nil;
  TIntArray(R) := D;
  WriteLn('array place ', R.P = Pointer(D), ' ', Length(TIntArray(R)));
  TIntArray(R) := nil;
  WriteLn('array place cleared ', R.P = nil);
  TPtrRec(E) := TPtrRec(D);
  WriteLn('array written ', Length(E), ' ', E[0]);
  TPtrRec(E).P := nil;
  WriteLn('array field cleared ', Length(E));
end;

procedure ByteStrings;
var
  A: AnsiString;
  RB: RawByteString;
  W: WideString;
  R: TPtrRec;
begin
  A := 'abc';
  R := TPtrRec(A);
  WriteLn('AnsiString ', R.P = Pointer(A), ' ', PAnsiChar(R.P), ' ', Length(AnsiString(TPtrRec(A))));
  RB := 'raw';
  WriteLn('RawByteString ', TPtrRec(RB).P = Pointer(RB));
  W := 'wide';
  R := TPtrRec(W);
  WriteLn('WideString ', R.P = Pointer(W), ' ', PWideChar(R.P));
end;

var
  GS: string;
  GR: TPtrRec;
  H: THolder;
begin
  Strings;
  Arrays;
  ByteStrings;
  GS := 'global';
  UniqueString(GS);
  GR := TPtrRec(GS);
  WriteLn('main ', GR.P = Pointer(GS), ' ', string(GR));
  H := THolder.Create;
  H.S := 'held';
  UniqueString(H.S);
  H.Swap;
  H.S := GS;
  H.Free;
  WriteLn('unit ', UnitBits('in unit'));
end.

(* Output:
record TRUE H field TRUE
halves TRUE TRUE
bytes TRUE TRUE
pointers TRUE
string of record Hello 5 Hello 5
empty TRUE
nil ""
written Hello TRUE
field cleared ""
pair written Hello
bytes cleared ""
string place Hello TRUE
string place cleared TRUE
array record TRUE 7
array of record 3 9
array place TRUE 3
array place cleared TRUE
array written 3 7
array field cleared 0
AnsiString TRUE abc 3
RawByteString TRUE
WideString TRUE wide
main TRUE global
method read TRUE held
method cleared "" held
method counted other 5
unit in unit 7
*)
