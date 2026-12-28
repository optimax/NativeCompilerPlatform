program UsesMakers;

{ Makers.Derived's classes made through the constructors they inherit, built against its .nlib and Makers.Base's without
  their sources: the makers this build makes are the units' code's, which the join keeps once (the across draft's section
  7.11, item 1). dcc64's output. }

{$APPTYPE CONSOLE}

uses
  Makers.Base, Makers.Derived;

var
  B: TBase;
begin
  B := TOverloaded.Create;
  WriteLn(B.Made);
  B.Free;
  B := TOverloaded.Create('o');
  WriteLn(B.Made);
  B.Free;
  B := TOverloaded.Create(2);
  WriteLn(B.Made);
  B.Free;
  B := TReintroduced.Create(True);
  WriteLn(B.Made);
  B.Free;
  B := TDeeper.CreateSized(3);
  WriteLn(B.Made, ' ', B.ClassName);
  B.Free;
  B := TDeeper.Create('d');
  WriteLn(B.Made, ' ', B.ClassName);
  B.Free;
end.
