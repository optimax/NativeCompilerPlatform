program ListOverloadErrors;

{ A bracketed list among overloads that dcc64 37.0 ranks alike or none of which takes it (TO-DO-PAS "Native Pascal: A
  Bracketed List Among Overloads of a Set and a Dynamic Array", its probes): an empty list to a set and to a dynamic
  array, an open array or an array of const E2251; values of the set's element type to a set and to an array of that
  type E2251, an enumeration's constants too; an integer constant to dynamic arrays of Integer and of Byte E2251, to an
  open array of Integer and an array of const too; a Char that is no constant to a set and an array of AnsiChar E2250; a
  list with a range to open arrays among overloads E2250. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TColor = (cRed, cGreen, cBlue);
  TColors = set of TColor;
  TColorArr = array of TColor;
  TByteSet = set of Byte;
  TCharSet = set of AnsiChar;
  TInts = array of Integer;
  TBytes2 = array of Byte;
  TAnsiChars = array of AnsiChar;

procedure Take(const S: TByteSet); overload; begin end;
procedure Take(const A: TInts); overload; begin end;
procedure TakeE(const S: TColors); overload; begin end;
procedure TakeE(const A: TColorArr); overload; begin end;
procedure TakeB(S: TByteSet); overload; begin end;
procedure TakeB(A: TBytes2); overload; begin end;
procedure TakeA(const S: TCharSet); overload; begin end;
procedure TakeA(const A: TAnsiChars); overload; begin end;
procedure TakeO(const S: TByteSet); overload; begin end;
procedure TakeO(const A: array of Integer); overload; begin end;
procedure TakeK(const S: TByteSet); overload; begin end;
procedure TakeK(const A: array of const); overload; begin end;
procedure TakeD(const A: TInts); overload; begin end;
procedure TakeD(const A: TBytes2); overload; begin end;
procedure TakeOK(const A: array of Integer); overload; begin end;
procedure TakeOK(const A: array of const); overload; begin end;
procedure TakeOI(const A: array of Integer); overload; begin end;
procedure TakeOI(X: Integer); overload; begin end;

var
  B: Byte;
  C: AnsiChar;
  WC: Char;
  E: TColor;

begin
  Take([]);
  TakeE([cRed]);
  TakeE([E]);
  TakeE([]);
  TakeB([B]);
  TakeA([C]);
  TakeA([WC]);
  TakeO([]);
  TakeK([]);
  TakeD([1]);
  TakeOK([1]);
  TakeOK([1, 2]);
  TakeOI([1..3]);
end.
