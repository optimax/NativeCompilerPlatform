program SystemRoutineArguments;

{ The arguments of GetDir, Truncate, SetTextBuf, SeekEof and SeekEoln as dcc64 37.0 checks them (TO-DO-PAS "Native
  Pascal: System Routines npas Lacks"): GetDir's drive an integer of any type, its folder a variable of any string type,
  a string constant and an array of characters E2197, any other value E2008; Truncate's file a typed or an untyped one,
  SeekEof's and SeekEoln's a text file, SetTextBuf's a text file, a variable and an integer, any other value E2008, a
  buffer that is no variable E2036; empty parentheses E2029 "Expression expected but ')' found"; an argument beyond
  theirs E2029 "')' expected but ',' found" at the comma, after which dcc64 reads on up to the next end; GetDir,
  Truncate and SetTextBuf named without parentheses E2029 "'(' expected", and an end after GetDir's and SetTextBuf's
  E2029 "Expression expected". }

{$APPTYPE CONSOLE}

var
  S: string;
  A: AnsiString;
  SS: ShortString;
  I: Integer;
  L: Int64;
  CA: array[0..9] of Char;
  T: Text;
  F: file of Integer;
  UF: file;
  Buf: array[0..99] of Byte;
  B: Boolean;
  P: Pointer;

const
  CS = 'abc';

procedure Folders;
begin
  GetDir('a', S);
  GetDir(0, I);
  GetDir(0, CA);
  GetDir(0, CS);
  GetDir(0);
  GetDir(1.5, S);
  GetDir(0, P);
  GetDir(1000, S);
  GetDir(L, A);
  GetDir(0, SS);
end;

procedure Files;
begin
  Truncate(T);
  Truncate(1);
  Truncate();
  Truncate(UF);
  Truncate(F);
  SetTextBuf(UF, Buf);
  SetTextBuf(SS, Buf);
  SetTextBuf(T, Buf, 'x');
  SetTextBuf(T, 5);
  SetTextBuf(T);
  SetTextBuf(T, Buf, L);
  B := SeekEof(UF);
  B := SeekEof(1);
  I := SeekEof;
  B := SeekEof(F);
  B := SeekEoln();
  B := SeekEof and SeekEoln(T) and SeekEoln;
end;

procedure TooManyGetDir;
begin
  GetDir(0, S, S);
end;

procedure TooManyTruncate;
begin
  Truncate(F, 1);
end;

procedure TooManySetTextBuf;
begin
  SetTextBuf(T, Buf, 1, 2);
end;

procedure TooManySeekEoln;
begin
  B := SeekEoln(T, T);
end;

procedure BareGetDir;
begin
  GetDir;
end;

procedure BareTruncate;
begin
  Truncate;
  B := True;
end;

begin
  Missing;
end.
