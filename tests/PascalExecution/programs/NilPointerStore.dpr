program NilPointerStore;

{ A store through a pointer known nil when the program is compiled, at -O2 too, raises EAccessViolation with System.SysUtils,
  caught by the handler, then runs the finally block and continues, as dcc64 37.0's program does (TO-DO-PAS "Native Pascal:
  A Store Through a Constant nil Pointer at -O2 as dcc64" and "Native Pascal: EAccessViolation Through a Nil Typed Pointer";
  Documents/architecture/access-violation-v1-draft.md, part 2): Write is inlined at -O2 and its pointer known nil, which
  HNIR's NullPointersFault keeps as a fault and the platform converts to EAccessViolation. dcc64 37.0's output. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

procedure Write(P: PInteger);
begin
  P^ := 1;
  WriteLn('written');
end;

var
  P: PInteger;
begin
  WriteLn('before');
  P := nil;
  try
    try
      Write(P);
    except
      on E: Exception do WriteLn('caught ', E.ClassName);
    end;
  finally
    WriteLn('finally');
  end;
  WriteLn('after');
end.
(* Output:
before
caught EAccessViolation
finally
after
*)
