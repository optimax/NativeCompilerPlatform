program NilTypeNames;

{ nil given to a type that takes no nil (TO-DO-PAS "Native Pascal: nil's Type Named Pointer in E2010"), as dcc64 37.0
  reports it: E2010 naming nil's type Pointer, assigned and as an argument. }

{$APPTYPE CONSOLE}

type
  TRec = record
    X: Integer;
  end;

procedure TakeInt(I: Integer);
begin
end;

procedure TakeStr(const S: string);
begin
end;

var
  S: string;
  I: Integer;
  D: Double;
  R: TRec;
  C: Char;
  B: Boolean;

begin
  S := nil;
  I := nil;
  D := nil;
  R := nil;
  C := nil;
  B := nil;
  TakeInt(nil);
  TakeStr(nil);
end.
