program ConstRefErrors;

{ Parameters Delphi passes by reference (TO-DO-PAS "Native Pascal: const [Ref] Parameters as the Caller's Variable"): a
  default value of a var, an out or a [Ref] parameter is E2239, as dcc64 37.0 reports it; an anonymous method cannot
  capture a const [Ref] parameter (E2555), where it captures a [Ref] const one, a [Ref] value one and a const record,
  each a copy. }

type
  TR24 = record A, B, C: Int64; end;
  TProc = reference to procedure;

function CaptureConstRef(const [Ref] X, Y: Integer): TProc;
begin
  Result := procedure
    begin
      WriteLn(X);
      WriteLn(Y);
    end;
end;

function CaptureOthers([Ref] const R: TR24; [Ref] N: Integer; const C: TR24): TProc;
begin
  Result := procedure
    begin
      WriteLn(R.A + N + C.A);
    end;
end;

procedure DefaultVar(var X: Integer = 5);
begin
end;

procedure DefaultOut(out X: Integer = 5);
begin
end;

procedure DefaultRefFirst([Ref] const X: Integer = 5);
begin
end;

procedure DefaultRefValue([Ref] X: Integer = 5);
begin
end;

procedure DefaultConstRef(const [Ref] X: Integer = 5);
begin
end;

procedure DefaultConst(const X: Integer = 5);
begin
end;

begin
end.
