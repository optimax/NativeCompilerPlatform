program FailedSetConstantInClass;

{ A class's constant and a generic class's whose set element is refused (SR = [1.5], [300]), as dcc64 37.0 types it
  (TO-DO-PAS "Native Pascal: A Failed Set Constant's Type After Its Error, as dcc64", its probes): of a set type after
  its error, E2010 'string' and 'Set' where a method gives it to a string. Written for these checks; the lines are
  dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TPlain = class
  const
    SR = [1.5];
  public
    procedure Show;
  end;

  TBox<T> = class
  const
    SR = [300];
  public
    procedure Show;
  end;

procedure TPlain.Show;
var
  S: string;
begin
  S := SR;
end;

procedure TBox<T>.Show;
var
  S: string;
begin
  S := SR;
end;

var
  B: TBox<Integer>;
begin
  B := nil;
end.
