program NarrowedTextWarnings;

{ UTF-16 text, a Variant or a record's Implicit string that is no constant given to an AnsiString or a short string, as
  dcc64 37.0 warns of its conversion (TO-DO-PAS "Native Pascal: W1058 for a String or a Char That Is No Constant Given
  to an AnsiString or a ShortString"): W1058 naming its type ('string' for a Char given to a short string, 'PWideChar'
  for a PChar, nothing for a PChar given to a short string) and the target's ('ShortString' for any short string);
  a record's Implicit as the string it gives, 'string'; assigned, passed and as a function's result; a typed constant
  is no constant. Nothing for a constant the code page holds. }

{$APPTYPE CONSOLE}

type
  TS5 = string[5];
  TRI = record
    X: Integer;
    class operator Implicit(const R: TRI): string;
  end;

class operator TRI.Implicit(const R: TRI): string;
begin
  Result := 'r';
end;

const
  KTW: Char = 'w';

procedure TakeA(const X: AnsiString); begin end;
procedure TakeSS(X: ShortString); begin end;

function GetSS(const X: string): ShortString;
begin
  Result := X;
end;

var
  U: string;
  W: WideString;
  C: Char;
  PC: PChar;
  V: Variant;
  RI: TRI;
  S: AnsiString;
  SS: ShortString;
  S5: TS5;
begin
  C := 'c';
  PC := nil;
  RI.X := 0;
  S := U;
  S := U + 'x';
  S := C;
  S := W;
  S := PC;
  S := V;
  S := RI;
  S := KTW;
  S := 'x';
  S := 'x' + 'y';
  SS := U;
  SS := C;
  SS := PC;
  SS := V;
  SS := RI;
  SS := KTW;
  S5 := U + U;
  S5 := C;
  SS := 'x';
  TakeA(U);
  TakeA(C);
  TakeSS(C);
  TakeSS(V);
  TakeA(RI);
  TakeSS(RI);
  SS := GetSS(U);
end.
