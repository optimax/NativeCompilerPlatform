program ConcatMovedPointerWarnings;
{ Concat's joins after a character pointer moved on by an integer and after the AnsiString a Variant beside a character
  pointer or an array of AnsiChar makes, as dcc64 37.0 warns of them (TO-DO-PAS "Native Pascal: Concat's Type After a
  Moved Pointer or a Variant's AnsiString, as dcc64", its probes): each step warned of as + warns of it, the join so far
  an AnsiString after a moved PAnsiChar (a string after a PChar), W1057 and W1058 as an AnsiString beside the next
  argument has them; a character constant beyond the ANSI code page beside a PAnsiChar, an array of AnsiChar or the
  AnsiString narrowed, W1062 (twice beside a pointer, as dcc64 counts it), a string constant beside a string W1058 'string'
  to 'AnsiString'; the program of the execution test ConcatAfterMovedPointer, cut to its joins. }

{$APPTYPE CONSOLE}

uses
  System.Variants;

procedure T(const S: ShortString); overload;
begin
end;

procedure T(const S: AnsiString); overload;
begin
end;

procedure T(const S: UnicodeString); overload;
begin
end;

procedure T(const S: WideString); overload;
begin
end;

procedure T(const V: Variant); overload;
begin
end;

const
  KZ = 'z';
  KXY = 'xy';

procedure Moved(PA: PAnsiChar; PC: PChar; I: Integer);
var
  S: string;
  A: AnsiString;
  SS: ShortString;
  AC: AnsiChar;
  C: Char;
  WS: WideString;
  U8: UTF8String;
  R: RawByteString;
begin
  T(Concat(PA, I, 'z'));
  T(Concat(PA, I, 'xy'));
  T(Concat(PA, I, KXY));
  T(Concat(PA, I, #$0101));
  T(Concat(PA, I, 'q'#$0101));
  T(Concat(PA, I, #$20AC));
  T(Concat(PA, I, #200));
  T(Concat(PA, I, S));
  T(Concat(PA, I, A));
  T(Concat(PA, I, SS));
  T(Concat(PA, I, AC));
  T(Concat(PA, I, C));
  T(Concat(PA, I, WS));
  T(Concat(PA, I, U8));
  T(Concat(PA, I, R));
  T(Concat(PA, I, 'z', S));
  T(Concat(PA, I, #$0101, S));
  T(Concat(I, PA, 'z'));
  T(Concat(PC, I, 'xy'));
  T(Concat(PC, I, A));
  T(Concat(PA, #$0101));
  T(Concat(A, #$0101));
  T(Concat(PC, #$0101));
end;

procedure Arrays(I: Integer);
var
  AA0: array[0..3] of AnsiChar;
  CA0: array[0..3] of Char;
  A: AnsiString;
begin
  T(Concat(AA0, I, 'xy'));
  T(Concat(AA0, I, #$0101));
  T(Concat(AA0, I, A));
  T(Concat(CA0, I, A));
  T(Concat(AA0, #$0101));
end;

procedure Variants(const V: Variant; PA: PAnsiChar; PC: PChar);
var
  AA0: array[0..3] of AnsiChar;
  S: string;
  C: Char;
  WS: WideString;
  U8: UTF8String;
  R: RawByteString;
begin
  T(Concat(V, PA, 'q'));
  T(Concat(V, PA, 'qr'));
  T(Concat(V, PA, #$0101));
  T(Concat(V, PA, 'q'#$0101));
  T(Concat(V, AA0, 'qr'));
  T(Concat(PA, V, 'q'));
  T(Concat(V, PC, 'q'));
  T(Concat(V, PA, S));
  T(Concat(V, PA, C));
  T(Concat(V, PA, WS));
  T(Concat(V, PA, U8));
  T(Concat(V, PA, R));
  T(Concat(V, PA, 'q', S));
  T(Concat(V, PA, 'q', V));
  T(Concat(PC, 2, V));
  T(Concat(PA, 1, V, 'z'));
end;

begin
end.
