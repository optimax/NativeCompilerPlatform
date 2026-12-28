program NoOverloadErrorCount;

{$APPTYPE CONSOLE}

// A call no overload takes (E2250) after 99 errors, as dcc64 37.0 counts it toward its limit of 100 (TO-DO-PAS
// "Native Pascal: What Section 16, Items 38 and 50 Still List After an Error, as dcc64", its probes): E2250, then
// E2226 on its line for an error it found checking the call against an overload, which it left out, before the
// errors after it. dcc64's lines. Written for these checks.

var
  J: Integer;
  S: string;

procedure Ov(A: Integer); overload; begin end;
procedure Ov(A: string); overload; begin end;
function Ovf(A: Integer): Integer; overload; begin Result := 0; end;
function Ovf(A: string): Integer; overload; begin Result := 0; end;

procedure Q0; begin
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
end;
procedure Q1; begin
  Ov(1.5);
end;
procedure Q2; begin
  J := 'y';
  J := 'y';
  J := 'y';
  J := 'y';
  J := 'y';
  J := 'y';
  J := 'y';
  J := 'y';
  J := 'y';
  J := 'y';
  J := 'y';
  J := 'y';
end;

begin
end.
