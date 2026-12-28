program ForwardClassLaterSection;

{$APPTYPE CONSOLE}

{ A class or an interface declared forward that its type section leaves incomplete, named in a later section (TO-DO-PAS
  "Native Pascal: A Forward Class Left Incomplete, Named in a Later Section, as dcc64", its probes), each on dcc64 37.0's
  line: E2086 at the section's end, then taken as completed: a heritage naming it no E2086, a class descending from it with
  none of TObject's members (TB.Create, B.Free E2003), a variable of it declared before the next E2003 for a field (A.F);
  a class of its name E2004 at the token after its keyword, its own type replacing it (N.G no error); an interface's
  declaration completing it (IA's P called); an interface with its heritage and a semicolon "'END' expected" there, an
  interface of no members (J: IE no error). }

type
  TA = class;
  IA = interface;

type
  TB = class(TA)
    procedure M;
  end;

  TC = class(TInterfacedObject, IA)
  end;

var
  A: TA;

type
  TA = class
    G: Integer;
  end;

  IA = interface
    procedure P;
  end;

  IE = interface(IInterface);

procedure TB.M;
begin
end;

var
  B: TB;
  N: TA;
  I: IA;
  J: IE;

begin
  B := TB.Create;
  B.Free;
  A := nil;
  A.F := 1;
  N := nil;
  N.G := 2;
  I := nil;
  I.P;
  J := nil;
end.
