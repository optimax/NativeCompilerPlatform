program OpenStringParameters;

{ A var ShortString parameter as an open string (TO-DO-PAS "Native Pascal: A var ShortString Parameter as an Open String"),
  as dcc64 37.0 passes it: any short string variable is given to it, the routine reads and writes the caller's variable, and
  High and SizeOf of the parameter are the variable's; an assignment to it, Insert and Str write no more than High. Given
  through an alias of ShortString, OpenString, another open string, a procedural variable, a method pointer, a virtual method
  and a bare inherited; a const ShortString's High stays 255. dcc64's output. }

{$APPTYPE CONSOLE}

type
  TS10 = string[10];
  TMy = ShortString;
  TFillProc = procedure(var S: ShortString);
  TFillMeth = procedure(var S: ShortString) of object;

  TFiller = class
    procedure Fill(var S: ShortString); virtual;
  end;

  TSub = class(TFiller)
    procedure Fill(var S: ShortString); override;
  end;

  TBare = class(TFiller)
    procedure Fill(var S: ShortString); override;
  end;

  TRec = record
    Name: string[6];
  end;

procedure FillMy(var S: TMy);
begin
  WriteLn('my ', High(S), ' ', SizeOf(S));
end;

procedure FillOpen(var S: OpenString);
begin
  WriteLn('open ', High(S), ' ', SizeOf(S));
end;

procedure Look(const S: ShortString);
begin
  WriteLn('look ', S, ' ', High(S), ' ', SizeOf(S));
end;

procedure Fill(var S: ShortString);
begin
  WriteLn('fill ', S, ' ', High(S), ' ', SizeOf(S), ' ', Length(S));
  S := S + '-0123456789';
end;

procedure Forward(var S: ShortString);
var
  L: ShortString;
begin
  Fill(S);
  FillOpen(S);
  Look(S);
  L := S;
  WriteLn('local ', L, ' ', High(L));
end;

procedure TFiller.Fill(var S: ShortString);
begin
  WriteLn('TFiller.Fill ', High(S));
  S := 'filler-filler';
end;

procedure TSub.Fill(var S: ShortString);
begin
  WriteLn('TSub.Fill ', High(S));
  inherited Fill(S);
end;

procedure TBare.Fill(var S: ShortString);
begin
  WriteLn('TBare.Fill ', High(S));
  inherited;
  S[1] := 'B';
end;

procedure Edit(var S: ShortString);
begin
  S[1] := 'X';
  Insert('ins', S, 2);
  Delete(S, 1, 1);
  WriteLn('edit ', S, ' ', Length(S));
  SetLength(S, 2);
  WriteLn('set ', S);
  Str(123456789, S);
  WriteLn('str ', S);
  FillChar(S, SizeOf(S), Ord('z'));
  S[0] := AnsiChar(High(S));
  WriteLn('fillchar ', S);
end;

var
  A: ShortString;
  B: TS10;
  C: string[3];
  D: string[200];
  R: TRec;
  Rows: array[1..2] of TS10;
  P: TFillProc;
  O: TFiller;
  M: TFillMeth;
begin
  A := 'a';
  Fill(A);
  WriteLn(A);
  B := 'b';
  FillMy(B);
  FillOpen(B);
  Forward(B);
  WriteLn(B);
  C := 'c';
  Forward(C);
  WriteLn(C);
  D := 'd';
  Fill(D);
  WriteLn(D);
  R.Name := 'r';
  Fill(R.Name);
  WriteLn(R.Name);
  Rows[2] := 'row';
  Fill(Rows[2]);
  WriteLn(Rows[2]);
  P := Fill;
  C := 'p';
  P(C);
  WriteLn(C);
  O := TSub.Create;
  C := 'o';
  O.Fill(C);
  WriteLn(C);
  M := O.Fill;
  B := 'm';
  M(B);
  WriteLn(B);
  O.Free;
  O := TBare.Create;
  C := 'x';
  O.Fill(C);
  WriteLn(C);
  O.Free;
  B := 'abcdefgh';
  Edit(B);
  WriteLn(B);
  C := 'abc';
  Edit(C);
  WriteLn(C);
end.

(* Output:
fill a 255 256 1
a-0123456789
my 10 11
open 10 11
fill b 10 11 1
open 10 11
look b-01234567 255 256
local b-01234567 255
b-01234567
fill c 3 4 1
open 3 4
look c-0 255 256
local c-0 255
c-0
fill d 200 201 1
d-0123456789
fill r 6 7 1
r-0123
fill row 10 11 3
row-012345
fill p 3 4 1
p-0
TSub.Fill 3
TFiller.Fill 3
fil
TSub.Fill 10
TFiller.Fill 10
filler-fil
TBare.Fill 3
TFiller.Fill 3
Bil
edit insbcdefg 9
set in
str 123456789
fillchar zzzzzzzzzz
zzzzzzzzzz
edit in 2
set in
str 123
fillchar zzz
zzz
*)
