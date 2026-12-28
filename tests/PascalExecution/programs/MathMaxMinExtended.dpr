program MathMaxMinExtended;
{ System.Math's Max and Min of Extended beside those of Single and Double, as dcc64 37.0 chooses among them (TO-DO-PAS
  "Compile VCL: The VCL's Errors in npas's Binding", Vcl.GraphUtil's Max(1, I / 96)): the overload each pair of arguments
  takes, by the type of its result, and its value. }
{$APPTYPE CONSOLE}

uses
  System.Math;

procedure Show(const Name: string; X: Integer); overload; begin WriteLn(Name, ' Integer ', X); end;
procedure Show(const Name: string; X: Cardinal); overload; begin WriteLn(Name, ' Cardinal ', X); end;
procedure Show(const Name: string; X: Int64); overload; begin WriteLn(Name, ' Int64 ', X); end;
procedure Show(const Name: string; X: Single); overload; begin WriteLn(Name, ' Single ', X:0:4); end;
procedure Show(const Name: string; X: Double); overload; begin WriteLn(Name, ' Double ', X:0:4); end;
procedure Show(const Name: string; X: Extended); overload; begin WriteLn(Name, ' Extended ', X:0:4); end;
procedure Show(const Name: string; X: Currency); overload; begin WriteLn(Name, ' Currency ', X:0:4); end;

var
  I: Integer;
  S: Single;
  D: Double;
  E: Extended;
begin
  I := 150; S := 1.25; D := 2.5; E := 3.75;
  Show('Max(1, I / 96)', Max(1, I / 96));
  Show('Max(96, I)', Max(96, I));
  Show('Max(D, 1.5)', Max(D, 1.5));
  Show('Max(S, 1.5)', Max(S, 1.5));
  Show('Max(S, D)', Max(S, D));
  Show('Max(1, D)', Max(1, D));
  Show('Max(I, 2.5)', Max(I, 2.5));
  Show('Min(E, 1)', Min(E, 1));
  Show('Max(S, I)', Max(S, I));
  Show('Max(E, D)', Max(E, D));
  Show('Min(S, E)', Min(S, E));
  Show('Min(1.5, 2.5)', Min(1.5, 2.5));
  Show('Min(E, E / 2)', Min(E, E / 2));
end.

(* Output:
Max(1, I / 96) Extended 1.5625
Max(96, I) Integer 150
Max(D, 1.5) Extended 2.5000
Max(S, 1.5) Extended 1.5000
Max(S, D) Double 2.5000
Max(1, D) Double 2.5000
Max(I, 2.5) Extended 150.0000
Min(E, 1) Extended 1.0000
Max(S, I) Single 150.0000
Max(E, D) Extended 3.7500
Min(S, E) Extended 1.2500
Min(1.5, 2.5) Extended 1.5000
Min(E, E / 2) Extended 1.8750
*)
