program NilAndRealCasts;

{ nil cast to a string, and an interface cast to and from a real (TO-DO-PAS "Native Pascal: string(nil), and Interfaces
  and Reals of 8 Bytes"), as dcc64 37.0 reports them: E2089 for string(nil) of each string type, a short string's too,
  where S := nil is taken; an interface and a real of 8 bytes (Double, Currency, Extended) cast either way are taken,
  one of 4 bytes (Single) is E2089. }

{$APPTYPE CONSOLE}

var
  S: string;
  A: AnsiString;
  W: WideString;
  U: UnicodeString;
  SS: ShortString;
  I: IInterface;
  D: Double;
  E: Extended;
  Si: Single;
  Cu: Currency;
  P: Pointer;

begin
  S := string(nil);
  A := AnsiString(nil);
  W := WideString(nil);
  U := UnicodeString(nil);
  SS := ShortString(nil);
  D := Double(I);
  I := IInterface(D);
  Cu := Currency(I);
  I := IInterface(Cu);
  E := Extended(I);
  Si := Single(I);
  I := IInterface(Si);
  P := Pointer(D);
  D := Double(P);
  I := IInterface(nil);
end.
