program TypeNotYetDefinedInItself;
{ A record's, an old-style object's, an array's or a set's own name inside its declaration, as dcc64 37.0 reports it
  (TO-DO-PAS "Native Pascal: A Type Declaration's Last Errors, as dcc64"): E2086 at each, a field's type, an array's
  element (in a field too), a set's base and a variant's field; not through a pointer, a type argument, a class, or a
  record's method's heading. Written for these checks; dcc64 37.0's lines. }
{$APPTYPE CONSOLE}

type
  TA = record X: TA; end;
  TB = record
    X: TB;
    Y: TB;
  end;
  TC = record X, Y: TC; end;
  TD = array[0..1] of TD;
  TE = array of TE;
  TF = set of TF;
  TG = object X: TG; end;
  TH = record X: array[0..1] of TH; end;
  TI = record case Integer of 0: (X: TI); end;
  TJ = record X: ^TJ; end;
  TK = record X: TArray<TK>; end;
  TL = class X: TL; end;
  TM = record procedure P(X: TM); function F: TM; end;
  TAfter = Integer;

procedure TM.P(X: TM);
begin
end;

function TM.F: TM;
begin
end;

var
  I: Integer;
  X: TAfter;

begin
  I := 'a';
  X := 'b';
end.
