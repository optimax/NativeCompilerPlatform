program VariantByteStrings;

{$APPTYPE CONSOLE}

{ A Variant or an OleVariant given to a byte or short string type, as dcc64 37.0 warns of it (TO-DO-PAS "Native Pascal:
  W1058 for a Variant Given to a ShortString or an AnsiString", its probes), each on dcc64's line: W1058 naming the
  value's type and the string's (a short string type's 'ShortString', a code page type's own name) for a ShortString, a
  string[N], an AnsiString, a RawByteString and a code page type; W1057 for a UTF8String; nothing for a WideString or
  a string; E2010 for an AnsiChar, a Char and a PAnsiChar. Assigned, in a routine and a method too, given as a value or
  a const argument, and as a function's result, by Result and by Exit. }

type
  TS5 = string[5];
  TCP = type AnsiString(1251);

  THolder = class
    FS: ShortString;
    FA: AnsiString;
    procedure Take(const V: Variant);
    function Give(const V: Variant): TS5;
  end;

procedure TakeSS(X: ShortString); begin end;
procedure TakeS5(X: TS5); begin end;
procedure TakeA(X: AnsiString); begin end;
procedure TakeU(X: UTF8String); begin end;
procedure TakeR(X: RawByteString); begin end;
procedure TakeW(X: WideString); begin end;
procedure TakeS(X: string); begin end;
procedure TakeCP(X: TCP); begin end;
procedure TakeCA(const X: AnsiString); begin end;
procedure TakeCSS(const X: ShortString); begin end;
procedure TakeCCP(const X: TCP); begin end;

var
  V: Variant;
  OV: OleVariant;
  SS: ShortString;
  S5: TS5;
  S3: string[3];
  A: AnsiString;
  U: UTF8String;
  R: RawByteString;
  W: WideString;
  S: string;
  CP: TCP;
  AC: AnsiChar;
  C: Char;
  PA: PAnsiChar;

procedure THolder.Take(const V: Variant);
begin
  FS := V;
  FA := V;
end;

function THolder.Give(const V: Variant): TS5;
begin
  Result := V;
end;

function GSS: ShortString; begin Result := V; end;
function GA: AnsiString; begin Result := V; end;
function GU: UTF8String; begin Result := V; end;
function GS5: TS5; begin Result := V; end;
function GR: RawByteString; begin Result := V; end;
function GCP: TCP; begin Result := V; end;
function GW: WideString; begin Result := V; end;
function GOA: AnsiString; begin Result := OV; end;
function ESS: ShortString; begin Exit(V); end;
function EA: AnsiString; begin Exit(OV); end;

procedure InRoutine;
var
  L: AnsiString;
  LS: string[10];
begin
  L := V;
  LS := OV;
end;

begin
  SS := V;
  S5 := V;
  S3 := V;
  A := V;
  U := V;
  R := V;
  W := V;
  S := V;
  CP := V;
  AC := V;
  C := V;
  PA := V;
  SS := OV;
  S5 := OV;
  A := OV;
  U := OV;
  R := OV;
  CP := OV;
  TakeSS(V);
  TakeS5(V);
  TakeA(V);
  TakeU(V);
  TakeR(V);
  TakeW(V);
  TakeS(V);
  TakeCP(V);
  TakeCA(V);
  TakeCSS(V);
  TakeCCP(V);
  TakeSS(OV);
  TakeA(OV);
  TakeU(OV);
end.
