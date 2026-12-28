program ModalResultTesters;
{ System.UITypes' IsPositiveResult, IsNegativeResult, IsAbortResult, IsAnAllResult and StripAllFromResult, as dcc64 37.0's
  (TO-DO-PAS "Compile VCL: The Run-Time Library's Names the VCL Uses That npas's Units Lack", Vcl.Controls' TModalResult
  testers): each modal result from mrNone to past mrYesToAll, and the extremes. }
{$APPTYPE CONSOLE}

uses
  System.UITypes;

var
  M: Integer;
begin
  for M := -1 to 16 do
    WriteLn(M, ' ', IsPositiveResult(M), ' ', IsNegativeResult(M), ' ', IsAbortResult(M), ' ', IsAnAllResult(M), ' ',
      StripAllFromResult(M));
  WriteLn(IsPositiveResult(High(Integer)), ' ', StripAllFromResult(Low(Integer)), ' ', StripAllFromResult(High(Integer)));
  WriteLn(IsPositiveResult(mrOk), ' ', IsNegativeResult(mrNo), ' ', IsAbortResult(mrCancel), ' ', StripAllFromResult(mrYesToAll) = mrYes);
end.

(* Output:
-1 FALSE FALSE FALSE FALSE -1
0 FALSE FALSE FALSE FALSE 0
1 TRUE FALSE FALSE FALSE 1
2 FALSE FALSE TRUE FALSE 2
3 FALSE FALSE TRUE FALSE 3
4 FALSE FALSE FALSE FALSE 4
5 FALSE FALSE FALSE FALSE 5
6 TRUE FALSE FALSE FALSE 6
7 FALSE TRUE FALSE FALSE 7
8 FALSE FALSE FALSE FALSE 8
9 FALSE FALSE FALSE FALSE 9
10 FALSE TRUE FALSE FALSE 10
11 TRUE FALSE FALSE FALSE 11
12 TRUE FALSE FALSE TRUE 1
13 FALSE TRUE FALSE TRUE 7
14 TRUE FALSE FALSE TRUE 6
15 FALSE FALSE FALSE FALSE 15
16 FALSE FALSE FALSE FALSE 16
FALSE -2147483648 2147483647
TRUE TRUE TRUE TRUE
*)
