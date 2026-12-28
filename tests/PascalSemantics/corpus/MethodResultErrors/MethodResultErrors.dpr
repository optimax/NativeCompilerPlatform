program MethodResultErrors;

{ A function's name assigned (TO-DO-PAS "Native Pascal: A Method's Name Assigned as Its Result"): another method's name
  in a method and a function's name outside it are not its Result, E2064 on dcc64 37.0's lines; an anonymous method
  that assigns the name of the function around it would capture its Result, E2555, which dcc64 reports at the
  function's end where no error came before, here not (TO-DO-PAS "Native Pascal: E2555 Only in the First Anonymous
  Method That Has One"; the corpus's AnonymousFunctionName). }

uses SysUtils;

type
  TCanvas = class
    function GetPixel: Integer;
    function Plain: Integer;
  end;

function TCanvas.GetPixel: Integer;
begin
  GetPixel := 1;
end;

function TCanvas.Plain: Integer;
begin
  GetPixel := 2;
  Plain := 3;
end;

function Other: Integer;
begin
  Other := 4;
end;

procedure NotAFunction;
begin
  Other := 5;
end;

function Outer(N: Integer): Integer;
var
  P: TProc;
begin
  Outer := N;
  P := procedure
    begin
      Outer := N + 1;
    end;
  P;
end;

begin
  Writeln(Outer(4));
end.
