program WriteBeforeSemicolon;

{ Write's or WriteLn's arguments ending at a token that is no comma or closing parenthesis, their parenthesis missing,
  the last of them a value it does not write (TO-DO-PAS "Native Pascal: New(P; and WriteLn(X; Read as dcc64 Reads Them",
  its probes): dcc64 37.0's E2054 alone, however far the token is, and the statements read on from that token; an
  earlier argument's E2054 before the "',' or ')' expected" of a last one it writes. Written for these checks; the lines
  are dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  PInt = ^Integer;
  TRec = record X: Integer; end;

var
  I: Integer; P: PInt; R: TRec; F: Text;

procedure WritePointer;
begin
  WriteLn(P              ;
  I := 'a';
end;

procedure WriteSecond;
begin
  WriteLn(1, P              ;
  I := 'a';
end;

procedure WriteRecord;
begin
  Write(R;
  I := 'a';
  I := 'b';
end;

procedure WriteInteger;
begin
  WriteLn(I;
  I := 'a';
end;

procedure WriteBeforeEnd;
begin
  I := 'a';
  WriteLn(P;
end;

procedure WriteFilePointer;
begin
  Write(F, P;
  I := 'a';
end;

procedure WriteBeforeBegin;
begin
  WriteLn(P;
  begin I := 'a'; end;
  I := 'b';
end;

procedure WriteBeforeName;
begin
  WriteLn(P   I := 'a';
  I := 'b';
end;

procedure WriteWidth;
begin
  WriteLn(P:3;
  I := 'a';
end;

procedure WriteTwoFar;
begin
  WriteLn(P,                R;
  I := 'a';
end;

procedure WriteTwoLines;
begin
  WriteLn(P,
    R;
  I := 'a';
end;

procedure WriteThenWritten;
begin
  WriteLn(P,                1;
  I := 'a';
end;

begin
  I := 'z';
end.
