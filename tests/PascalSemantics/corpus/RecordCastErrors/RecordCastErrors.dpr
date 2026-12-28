program RecordCastErrors;
{ A record cast to a record of another size (TO-DO-PAS "Native Pascal: A Record Cast to Another Record of Its Size"),
  E2089 as dcc64 37.0 reports it: as a value, as a field's place, as a whole assignment's target, as a var argument and
  read through a field. Records of one size, a record cast to its own type and an untyped parameter read and written as
  records of any size are taken. Written for these checks. }

type
  TPair = record
    A, B: Integer;
  end;

  TQuad = record
    W0, W1, W2, W3: Word;
  end;

  TTriple = record
    A, B, C: Integer;
  end;

procedure Change(var T: TTriple);
begin
  T.C := 0;
end;

procedure Handle(var Message);
begin
  TPair(Message).A := TTriple(Message).C;
end;

var
  P: TPair;
  Q: TQuad;
  T: TTriple;
begin
  T := TTriple(P);
  TTriple(P).C := 1;
  TPair(T) := P;
  Change(TTriple(Q));
  WriteLn(TQuad(T).W0);
  Q := TQuad(P);
  TQuad(P).W3 := 1;
  TPair(Q) := P;
  TPair(P).B := 2;
  Handle(P);
end.
