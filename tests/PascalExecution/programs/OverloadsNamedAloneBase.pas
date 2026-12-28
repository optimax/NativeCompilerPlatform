unit OverloadsNamedAloneBase;

{ The ancestor and the routines OverloadsNamedAlone.dpr overloads (TO-DO-PAS "Native Pascal: An Overloaded Routine Named
  Without Parentheses Where Its First Overload Takes Parameters"). }

interface

type
  TBase = class
    Made: string;
    constructor Create; overload;
    function Get: string; overload;
    procedure Show; overload;
    class function Make: TBase; overload;
  end;

function G: string; overload;
procedure Q; overload;

implementation

constructor TBase.Create;
begin
  Made := 'TBase.Create';
end;

function TBase.Get: string;
begin
  Result := 'TBase.Get of ' + Made;
end;

procedure TBase.Show;
begin
  WriteLn('TBase.Show of ', Made);
end;

class function TBase.Make: TBase;
begin
  Result := TBase.Create;
  Result.Made := 'TBase.Make of ' + ClassName;
end;

function G: string;
begin
  Result := 'OverloadsNamedAloneBase.G';
end;

procedure Q;
begin
  WriteLn('OverloadsNamedAloneBase.Q');
end;

end.
