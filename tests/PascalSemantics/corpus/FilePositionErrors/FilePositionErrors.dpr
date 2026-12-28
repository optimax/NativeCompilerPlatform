program FilePositionErrors;

{ FilePos and FileSize, which the compiler compiles itself (TO-DO-PAS "Native Pascal: FilePos and FileSize of a const File
  Parameter"), on dcc64 37.0's lines: of what is no file E2008, an integer's, a string's, a constant's and a function's
  result's; with empty parentheses E2029; of a file of any kind, a const parameter's and a typecast's too, taken. }

var
  I: Integer;
  S: string;
  L: Int64;
  F: file;
  T: Text;

function G: Integer;
begin
  Result := 0;
end;

procedure P(const X: file; const Y: Text);
begin
  L := FilePos(X) + FileSize(X) + FilePos(Y) + FileSize(Y);
end;

begin
  L := FileSize(I);
  L := FileSize(S);
  L := FileSize(5);
  L := FilePos(I);
  L := FileSize(G);
  L := FilePos(file(F)) + FileSize(T);
  L := FilePos();
end.
