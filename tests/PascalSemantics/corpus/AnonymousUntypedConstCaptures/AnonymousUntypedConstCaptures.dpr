program AnonymousUntypedConstCaptures;
{ An untyped const parameter around an anonymous method, as dcc64 37.0 refuses it (TO-DO-PAS "Native Pascal: E2555 for an
  Untyped const Parameter in an Anonymous Method", its probes): an anonymous method cannot capture an untyped const
  parameter, nor a const [ref] one, read through a cast, passed on, given to Move or its address taken, E2555 at its name,
  in a routine that is never called too; a routine nested in the anonymous method's routine can use it. dcc64 reports E2555
  only in the first anonymous method that has one (the corpus's AnonymousCaptureOrder), Make's here; each other routine alone
  in a program has its E2555 too (the task's probes). }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TF = reference to function: Integer;

  TThing = class
    procedure Go(const X);
  end;

function Make(const X): TF;
begin
  Result := function: Integer
    begin
      Result := Integer(X);
    end;
end;

procedure Addr(const X);
var
  P: TProc;
begin
  P := procedure
    begin
      WriteLn(NativeInt(@X) <> 0);
    end;
end;

procedure Take(const Y);
begin
end;

procedure Passes(const X);
var
  P: TProc;
  N: Integer;
begin
  N := 0;
  P := procedure
    begin
      Take(X);
      Move(X, N, 4);
    end;
end;

procedure Refs(const [ref] X);
var
  P: TProc;
begin
  P := procedure
    begin
      WriteLn(Integer(X));
    end;
end;

procedure Nested(const X);
  procedure Inner;
  begin
    WriteLn(Integer(X));
  end;
begin
  Inner;
end;

procedure TThing.Go(const X);
var
  P: TProc;
begin
  P := procedure
    begin
      WriteLn(Byte(X));
    end;
end;

begin
end.
