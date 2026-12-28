program RecordTypecasts;
{ Typecasts between a record and an ordinal of one size (TO-DO-PAS "Native Pascal: Typecasts Between Records and Ordinals
  of One Size"): an ordinal's bits read as a record, TWordRec(W).Lo as the VCL's Vcl.ImgList reads a Word, of a variable
  and of an object's field; a record's bits as an integer, a character, an enumeration or a Boolean; and the typecast as
  a place, assigned, its field assigned, passed by var. dcc64 prints the same. }
{$APPTYPE CONSOLE}
type
  TWordRec = packed record
    case Integer of
      0: (Lo, Hi: Byte);
      1: (Bytes: array[0..1] of Byte);
  end;
  TLongRec = packed record
    case Integer of
      0: (Lo, Hi: Word);
      1: (Words: array[0..1] of Word);
      2: (Bytes: array[0..3] of Byte);
  end;
  TPair = record A, B: Byte; end;
  TOne = record V: Byte; end;
  TColor3 = (cRed, cGreen, cBlue);
  THolder = class
    Value: Word;
  end;
var
  W: Word;
  C: Cardinal;
  R: TPair;
  L: TLongRec;
  One: TOne;
  Ch: WideChar;
  Holder: THolder;
procedure Bump(var Value: Byte);
begin
  Inc(Value, 10);
end;
begin
  W := $4C49;
  WriteLn('read ', TWordRec(W).Lo = $49, ' ', TWordRec(W).Hi, ' ', TWordRec(W).Bytes[0]);
  TWordRec(W).Hi := 1;
  WriteLn('field written ', W);
  Bump(TWordRec(W).Lo);
  WriteLn('var ', W);
  C := $11223344;
  WriteLn('long ', TLongRec(C).Lo, ' ', TLongRec(C).Hi, ' ', TLongRec(C).Bytes[3]);
  TLongRec(C).Words[0] := 0;
  WriteLn('long written ', C);
  R.A := 7;
  R.B := 9;
  WriteLn('to integers ', Word(R), ' ', SmallInt(R));
  L.Lo := 1;
  L.Hi := 2;
  WriteLn('to longs ', Cardinal(L), ' ', Integer(L));
  Ch := 'A';
  WriteLn('char ', TPair(Ch).A, ' ', TPair(Ch).B);
  R := TPair(W);
  WriteLn('assigned ', R.A, ' ', R.B);
  W := Word(R) + 1;
  WriteLn('arithmetic ', W);
  One.V := 2;
  WriteLn('enumeration ', Ord(TColor3(One)), ' ', TColor3(One) = cBlue, ' ', Boolean(One), ' ', AnsiChar(One) = #2);
  TPair(W) := R;
  WriteLn('place assigned ', W);
  Holder := THolder.Create;
  Holder.Value := $0A0B;
  WriteLn('object field ', TWordRec(Holder.Value).Hi);
  TWordRec(Holder.Value).Lo := 0;
  WriteLn('object field written ', Holder.Value);
  Holder.Free;
end.

(* Output:
read TRUE 76 73
field written 329
var 339
long 13124 4386 17
long written 287440896
to integers 2311 2311
to longs 131073 131073
char 65 0
assigned 83 1
arithmetic 340
enumeration 2 TRUE TRUE TRUE
place assigned 339
object field 10
object field written 2560
*)
