program TypedFileNamedText;

{$APPTYPE CONSOLE}

// A typed file of no name (file of Integer, file of a record, an array of file of Byte's element) in E2010, E2014 and
// E2033, which dcc64 37.0 names 'Text' (TO-DO-PAS "Native Pascal: A Statement After a Call Ended at a Semicolon, and
// Item 38's Older Cases, as dcc64", its probes: Move's count given one E2010 'Int64' and 'Text'); an untyped file
// 'file', a named one its name, a Text 'Text'. dcc64's lines. Written for these checks.

type
  TRec = record X: Integer; end;
  TIntFile = file of Integer;

var
  J: Integer;
  B: array[0..3] of Byte;
  F: file of Integer;
  FR: file of TRec;
  FU: file;
  FT: TIntFile;
  T: Text;
  S: string;
  A: array of file of Byte;
  P: ^Integer;

procedure V(var X: Integer); begin end;
procedure W(X: Integer); begin end;

procedure P1; begin
  Move(B, B, F);
end;
procedure P2; begin
  J := F;
end;
procedure P3; begin
  Move(B, B, FU);
end;
procedure P4; begin
  Move(B, B, FR);
end;
procedure P5; begin
  Move(B, B, T);
end;
procedure P6; begin
  S := F;
end;
procedure P7; begin
  FillChar(B, F, 0);
end;
procedure P8; begin
  FillChar(B, 1, F);
end;
procedure P9; begin
  Move(B, B, FT);
end;
procedure P10; begin
  SetLength(S, F);
end;
procedure P11; begin
  Delete(S, 1, F);
end;
procedure P12; begin
  J := FR;
end;
procedure P13; begin
  J := FU;
end;
procedure P14; begin
  Inc(J, F);
end;
procedure P15; begin
  S := Copy(S, 1, F);
end;
procedure P16; begin
  GetMem(B, F);
end;
procedure P17; begin
  F;
end;
procedure P18; begin
  V(F);
end;
procedure P19; begin
  W(F);
end;
procedure P20; begin
  J := A;
end;
procedure P21; begin
  P := @F;
  J := @F;
end;
procedure P22; begin
  J := A[0];
end;

begin
end.
