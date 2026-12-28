program HelperMembersBare;
{ A class helper's members named bare (TO-DO-PAS "Native Pascal: A Class Helper's Methods Named Bare in a Descendant's
  Methods"), as dcc64 37.0 finds them: in a method of a descendant of the helped class, its method, function, class method
  and property, on Self (HM, HF, HCM, HP), and in a class method its class method; in the helped class's own method too;
  a helper's member before the class's own of that name (Shared) and before a global routine (Glob), in the class's
  methods and its descendant's; a nearer descendant's own member before the helper's (TBaz.Shared); and in a with
  statement on a descendant's object, the helper's members on that object. }

{$APPTYPE CONSOLE}

type
  TFoo = class
    N: Integer;
    procedure Own;
    procedure Shared;
    procedure Calls;
  end;
  TFooHelper = class helper for TFoo
    procedure HM;
    function HF: Integer;
    class procedure HCM;
    function GetHP: Integer;
    property HP: Integer read GetHP;
    procedure Shared;
    procedure Glob;
  end;
  TBar = class(TFoo)
    procedure Test;
    procedure Test3;
    class procedure CTest;
  end;
  TBaz = class(TBar)
    procedure Shared;
    procedure Test2;
  end;

procedure Glob;
begin
  Writeln('global Glob');
end;

procedure TFoo.Own;
begin
  Writeln('Own ', N);
end;

procedure TFoo.Shared;
begin
  Writeln('TFoo.Shared');
end;

procedure TFoo.Calls;
begin
  HM;
  Shared;
  Glob;
end;

procedure TFooHelper.HM;
begin
  Writeln('HM ', N, ' ', ClassName);
end;

function TFooHelper.HF: Integer;
begin
  Result := N * 10;
end;

class procedure TFooHelper.HCM;
begin
  Writeln('HCM ', ClassName);
end;

function TFooHelper.GetHP: Integer;
begin
  Result := N + 100;
end;

procedure TFooHelper.Shared;
begin
  Writeln('TFooHelper.Shared');
end;

procedure TFooHelper.Glob;
begin
  Writeln('helper Glob');
end;

procedure TBar.Test;
begin
  HM;
  Writeln(HF);
  HCM;
  Writeln(HP);
  Self.HM;
  Own;
end;

procedure TBar.Test3;
begin
  Shared;
  Glob;
end;

class procedure TBar.CTest;
begin
  HCM;
end;

procedure TBaz.Shared;
begin
  Writeln('TBaz.Shared');
end;

procedure TBaz.Test2;
var
  B: TBar;
begin
  HM;
  Writeln(HF + 1);
  Writeln(HP);
  Shared;
  B := TBar.Create;
  B.N := 9;
  with B do
  begin
    HM;
    Shared;
    Writeln(HF);
  end;
  B.Free;
end;

var
  F: TFoo;
  B: TBar;
  Z: TBaz;
begin
  F := TFoo.Create;
  F.N := 1;
  F.Calls;
  B := TBar.Create;
  B.N := 3;
  B.Test;
  B.Test3;
  TBar.CTest;
  Z := TBaz.Create;
  Z.N := 7;
  Z.Test2;
  F.Free;
  B.Free;
  Z.Free;
end.

(* Output:
HM 1 TFoo
TFooHelper.Shared
helper Glob
HM 3 TBar
30
HCM TBar
103
HM 3 TBar
Own 3
TFooHelper.Shared
helper Glob
HCM TBar
HM 7 TBaz
71
107
TBaz.Shared
HM 9 TBar
TFooHelper.Shared
90
*)
