program ReadUntypedAndFiles;

{ ReadLn of an untyped parameter's value before a semicolon, E2055 alone, and of a text file after one, E2055, as dcc64
  37.0 checks them (TO-DO-PAS "Native Pascal: E2055 for Read and ReadLn of a Pointer or a Record, as dcc64", its
  probes); after a typed file a pointer E2010 naming both. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I: Integer; F, G: Text; FI: file of Integer; P: Pointer;

procedure U1(var X);
begin
  ReadLn(X;
  I := 'a';
end;

procedure U2;
begin
  ReadLn(F, G);
end;

procedure U3;
begin
  Read(FI, P);
end;

procedure U4;
begin
  ReadLn(G);
end;

procedure U5(var X);
begin
  ReadLn(I, X;
  I := 'b';
end;

begin
  I := 0;
end.
