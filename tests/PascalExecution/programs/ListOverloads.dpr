program ListOverloads;
{ A bracketed list among overloads of a set and a dynamic array, an open array or an array of const, as dcc64 37.0
  chooses (TO-DO-PAS "Native Pascal: A Bracketed List Among Overloads of a Set and a Dynamic Array", its probes): a list
  of constants within the set's element type takes the set's before a dynamic array's of any element type, after an open
  array's and an array of const's; a value of the set's element type the set's before a value of another type's, a
  value of another type the array's; a constant beyond the set's element type the array's; characters of the other size
  as each takes them; ranges the set's. Written for these checks. }
{$APPTYPE CONSOLE}

type
  TByteSet = set of Byte;
  TCharSet = set of AnsiChar;
  TSmall = 0..10;
  TSmallSet = set of TSmall;
  TInts = array of Integer;
  TBytes2 = array of Byte;
  TChars = array of Char;
  TAnsiChars = array of AnsiChar;
  TStrs = array of string;
  TReals = array of Double;

procedure Take(const S: TByteSet); overload; begin Writeln('set of Byte'); end;
procedure Take(const A: TInts); overload; begin Writeln('TInts ', Length(A)); end;
procedure TakeB(S: TByteSet); overload; begin Writeln('B set of Byte'); end;
procedure TakeB(A: TBytes2); overload; begin Writeln('B TBytes ', Length(A)); end;
procedure TakeR(const S: TByteSet); overload; begin Writeln('R set of Byte'); end;
procedure TakeR(const A: TReals); overload; begin Writeln('R TReals ', Length(A)); end;
procedure TakeS(const S: TSmallSet); overload; begin Writeln('S set of TSmall'); end;
procedure TakeS(const A: TInts); overload; begin Writeln('S TInts ', Length(A)); end;
procedure TakeC(const S: TCharSet); overload; begin Writeln('C set of AnsiChar'); end;
procedure TakeC(const A: TChars); overload; begin Writeln('C TChars ', Length(A)); end;
procedure TakeA(const S: TCharSet); overload; begin Writeln('A set of AnsiChar'); end;
procedure TakeA(const A: TAnsiChars); overload; begin Writeln('A TAnsiChars ', Length(A)); end;
procedure TakeT(const S: TCharSet); overload; begin Writeln('T set of AnsiChar'); end;
procedure TakeT(const A: TStrs); overload; begin Writeln('T TStrs ', Length(A)); end;
procedure TakeO(const S: TByteSet); overload; begin Writeln('O set of Byte'); end;
procedure TakeO(const A: array of Integer); overload; begin Writeln('O open ', Length(A)); end;
procedure TakeK(const S: TByteSet); overload; begin Writeln('K set of Byte'); end;
procedure TakeK(const A: array of const); overload; begin Writeln('K const ', Length(A)); end;

var
  I: Integer;
  B: Byte;
  W: Word;
  C: AnsiChar;
  WC: Char;

begin
  I := 3; B := 4; W := 5; C := 'x'; WC := 'y';
  Take([1, 2]);
  Take([200]);
  Take([B]);
  Take([1, B]);
  Take([1..3]);
  Take([I]);
  Take([W]);
  Take([B, I]);
  Take([300]);
  Take([-1]);
  TakeB([1, 2]);
  TakeB([I]);
  TakeB([300]);
  TakeR([1]);
  TakeR([B]);
  TakeR([I]);
  TakeS([1]);
  TakeS([200]);
  TakeS([B]);
  TakeC(['a', 'b']);
  TakeC([C]);
  TakeC([WC]);
  TakeC([C, 'a']);
  TakeA(['a']);
  TakeA([C, 'a']);
  TakeT(['a']);
  TakeT([C]);
  TakeT([WC]);
  TakeO([1, 2]);
  TakeO([I]);
  TakeO([B]);
  TakeO([1, B]);
  TakeO([1..2]);
  TakeK([1, 2]);
  TakeK([I]);
  TakeK([B]);
  TakeK([1..2]);
end.

(* Output:
set of Byte
set of Byte
set of Byte
set of Byte
set of Byte
TInts 1
TInts 1
TInts 2
TInts 1
TInts 1
B set of Byte
B TBytes 1
B TBytes 1
R set of Byte
R set of Byte
R TReals 1
S set of TSmall
S TInts 1
S TInts 1
C TChars 2
C set of AnsiChar
C TChars 1
C set of AnsiChar
A set of AnsiChar
A set of AnsiChar
T set of AnsiChar
T set of AnsiChar
T TStrs 1
O open 2
O open 1
O set of Byte
O set of Byte
O set of Byte
K const 2
K const 1
K set of Byte
K set of Byte
*)
