program CaseLabelsJoined;

{ The labels of one case item next to each other held as one range, in any order, as dcc64 37.0 holds them (TO-DO-PAS
  "Native Pascal: A Case Label's Diagnostics on the Line of the Token After It"): a later label that meets the range keeps
  only its values below the label, so that after 1, 2: and 1:, 2 is no duplicate; the labels of different items are not
  joined, so that after 1: 2: and 1:, 2 is E2030. Written for these checks. }

var
  I: Integer;

begin
  case I of
    1, 2: ;
    3, 1, 4: ;
    2: ;
  end;
  case I of
    1: ;
    2: ;
    3, 1, 4: ;
    2: ;
  end;
  case I of
    2, 1: ;
    1: ;
    2: ;
  end;
  case I of
    1, 3: ;
    1: ;
    3: ;
  end;
  case I of
    1..2, 3: ;
    1: ;
    3: ;
  end;
  case I of
    1, 2, 3: ;
    2: ;
    1: ;
    3: ;
  end;
  case I of
    1, 3, 2: ;
    1: ;
    3: ;
  end;
  case I of
    5: ;
    1, 2: ;
    2: ;
    5: ;
  end;
  case I of
    1: ;
    2, 3: ;
    2: ;
    3: ;
  end;
  case I of
    3, 2, 1: ;
    3: ;
    1: ;
    2: ;
  end;
  case I of
    1: ;
    2: ;
    3: ;
    1: ;
    2: ;
  end;
end.
