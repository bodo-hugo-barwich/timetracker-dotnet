#!/usr/bin/perl
use strict;
use warnings;
use utf8;

use Path::Tiny;
use HTTP::Tiny;
use JSON       qw(encode_json decode_json);
use Data::Dump qw(dump);
use Text::CSV;

# ============================================
# CONFIGURATION - Configuration Loading
# ============================================

my $main_dir   = find_main_directory();
my $github_dir = $main_dir->child('.github');

# Priority: 1) ENV vars, 2) YAML config, 3) Interactive prompt
my ( $GITHUB_TOKEN, $OWNER, $REPO, $ISSUES_FILE, $COMMENTS_FILE );
my $SKIP_CLOSED     = 0;
my $CREATE_COMMENTS = 0;

# Load from environment variables (highest priority)
if ( $ENV{GITHUB_TOKEN} && $ENV{GITHUB_OWNER} && $ENV{GITHUB_REPO} ) {
    $GITHUB_TOKEN  = $ENV{GITHUB_TOKEN};
    $OWNER         = $ENV{GITHUB_OWNER};
    $REPO          = $ENV{GITHUB_REPO};
    $ISSUES_FILE   = $ENV{GITHUB_ISSUES};
    $COMMENTS_FILE = $ENV{GITHUB_COMMENTS};
}

# Load from YAML config file
elsif ( $github_dir->child('.import_config.yaml')->exists() ) {
    eval {
        require YAML;
        YAML->import;

        my $cfg = YAML::LoadFile( $github_dir->child('.import_config.yaml')->stringify() );

        $GITHUB_TOKEN  = $cfg->{token};
        $OWNER         = $cfg->{owner};
        $REPO          = $cfg->{repo};
        $ISSUES_FILE   = $cfg->{issues_file};
        $COMMENTS_FILE = $cfg->{comments_file};
    };

    warn "YAML load failed: $@" if $@;
}
elsif ( $github_dir->child('import_config.yml')->exists() ) {
    eval {
        require YAML;
        YAML->import;

        my $cfg = YAML::LoadFile( $github_dir->child('import_config.yml')->stringify() );

        $GITHUB_TOKEN  = $cfg->{token};
        $OWNER         = $cfg->{owner};
        $REPO          = $cfg->{repo};
        $ISSUES_FILE   = $cfg->{issues_file};
        $COMMENTS_FILE = $cfg->{comments_file};
    };

    warn "YAML load failed: $@" if $@;
}

# Fall back to interactive prompt
else {
    print "No config found. Enter details:\n";
    print "GitHub Token: ";
    $GITHUB_TOKEN = <STDIN>;
    chomp $GITHUB_TOKEN;

    print "Repository Owner: ";
    $OWNER = <STDIN>;
    chomp $OWNER;

    print "Repository Name: ";
    $REPO = <STDIN>;
    chomp $REPO;

    print "Issues Output file (default: github_issues.csv): ";
    my $input = <STDIN>;
    chomp $input;
    $ISSUES_FILE = $input;

    print "Comments Output file (default: github_comments.csv): ";
    $input = <STDIN>;
    chomp $input;
    $COMMENTS_FILE = $input;
}

$ISSUES_FILE //= 'github_issues.csv';
$ISSUES_FILE = $github_dir->child($ISSUES_FILE)->stringify();

$COMMENTS_FILE //= 'github_comments.csv';
$COMMENTS_FILE = $github_dir->child($COMMENTS_FILE)->stringify();

# Validate
die "Error: No GitHub token provided\n"     unless $GITHUB_TOKEN;
die "Error: No repository owner provided\n" unless $OWNER;
die "Error: No repository name provided\n"  unless $REPO;

print "\nUsing configuration:\n";
print "  Owner:Repo = $OWNER/$REPO\n";
print "  Output Issues = $ISSUES_FILE\n";
print "  Token = " . substr( $GITHUB_TOKEN, 0, 15 ) . "..." . ( "x" x ( length($GITHUB_TOKEN) - 18 ) ) . "\n\n";

# ============================================
# SETUP
# ============================================

my $http    = HTTP::Tiny->new( agent => 'GitHub-Issues-Export-Script' );
my %headers = (
    content_type           => 'application/json',
    'Accept'               => 'application/vnd.github+json',
    'X-GitHub-Api-Version' => '2026-03-10',
    'Authorization'        => "Bearer $GITHUB_TOKEN",
);

# ============================
# Fetch all Labels
# ============================

# Fetch existing labels from destination repo (to validate)
print "* Checking destination repo labels...\n";

my $labels_resp     = $http->get( "https://api.github.com/repos/$OWNER/$REPO/labels", { headers => \%headers } );
my %existing_labels = ();

if ( $labels_resp->{success} ) {
    my $repository_labels = decode_json( $labels_resp->{content} );

    print "  Labels - dmp:\n", dump($repository_labels), "\n";

    for my $label ( @{$repository_labels} ) {
        $existing_labels{ lc $label->{name} } = $label->{name};
    }
}

# ============================
# Fetch all Issues
# ============================

my $url  = "https://api.github.com/repos/$OWNER/$REPO/issues?state=all&sort=created&direction=asc&per_page=100&page=";
my $page = 1;
my @all_issues;
my %existing_issues = ();

print "* Fetching issues ...\n";

while (1) {
    my $response = $http->get( $url . $page, { headers => \%headers } );

    if ( !$response->{success} ) {
        die "  Issues Page ($page): Fetch failed with [$response->{status}] '$response->{reason}'\n" . "Response: ",
          substr( $response->{content}, 0, 200 ), "\n";
    }

    my $issues = decode_json( $response->{content} );

    print "  Issues - dmp:\n", dump($issues), "\n";

    last unless @$issues;

    push @all_issues, @$issues;
    print "  Page $page: fetched ", scalar(@$issues), " issues (total: ", scalar(@all_issues), ")\n";

    $page++;

    last if @$issues < 100;
}

%existing_issues = map { $_->{title} => $_ } @all_issues;

# ============================
# Read Issue File
# ============================

open my $csv_fh, "<:encoding(utf8)", $ISSUES_FILE
  or die "Issues Import File '$ISSUES_FILE': Read Open failed! Message: $!\n";

my $csv = Text::CSV->new( { binary => 1, blank_is_undef => 1 } );

my @cols         = @{ $csv->getline($csv_fh) };
my $row          = {};
my %new_labels   = ();
my $issue        = {};
my $issue_update = 0;

my $created_count = 0;
my $error_count   = 0;
my $label_count   = 0;
my $line_num      = 1;

print "\nStarting import...\n";

$csv->bind_columns( \@{$row}{@cols} );

while ( $csv->getline($csv_fh) ) {
    $line_num++;

    # Skip closed issues if configured
    next if $SKIP_CLOSED && lc( $row->{state} // '' ) eq 'closed';

    $row->{title} =~ s/\\x2c/,/g;    # Restore commas

    $row->{body} =~ s/\\x0a/\n/g;    # Restore newlines
    $row->{body} =~ s/\\x2c/,/g;     # Restore commas

    # Build payload for API
    my $payload = {
        title => $row->{title},
        body  => $row->{body},
    };

    # Handle labels (normalize case)
    if ( defined $row->{labels} && $row->{labels} ne '' ) {
        my @valid_labels;

        for my $lbl ( split /,/, $row->{labels} ) {
            $lbl = trim($lbl);

            my ( $lbl_name, $lbl_color ) = parse_label($lbl);

            if ( defined $existing_labels{ lc $lbl_name } ) {
                push @valid_labels, $existing_labels{ lc $lbl_name };
            }
            elsif ( !defined $new_labels{ lc $lbl_name } ) {
                $new_labels{ lc $lbl_name } = $lbl_color;
                $issue_update = 1;
            }
        }

        $payload->{labels} = \@valid_labels if @valid_labels;
    }

    $issue_update = 1 if $row->{state} eq 'closed';

    if ( !defined $existing_issues{ $row->{title} } ) {

        # Create the issue
        print "  Issue ($row->{number}) '$row->{title}': Importing ...\n";

        my $resp = $http->post(
            "https://api.github.com/repos/$OWNER/$REPO/issues",
            {
                headers => \%headers,
                content => encode_json($payload),
            }
        );

        if ( $resp->{success} ) {
            $issue = decode_json( $resp->{content} );

            print "  Issue ($issue->{number}) - dmp:\n", dump($issue), "\n";

            print "  [   OK   ] Issue '$issue->{title}': Issue ($issue->{number}) was created.\n";

            # Count the created issues
            $created_count++;
        }
        else {
            warn "  [ Failed ] Error: $resp->{status} $resp->{reason}\n";
            print "  Response: ", $resp->{content}, "\n";

            $error_count++;

            $issue        = {};
            $issue_update = 0;
        }
    }
    else {
        $issue = $existing_issues{ $row->{title} };

        print "  Issue ($issue->{number}) ext - dmp:\n", dump($issue), "\n";
    }

    if ( $issue_update && %{$issue} ) {
        if ( scalar( keys %new_labels ) ) {
        }

        if ( $row->{state} eq 'closed' ) {
            $payload = {
                state        => $row->{state},
                state_reason => (
                      $row->{state_reason} eq 'completed'
                    ? $row->{state_reason}
                    : undef
                ),
            };

            my $resp = $http->request(
                'PATCH',
                "https://api.github.com/repos/$OWNER/$REPO/issues/$issue->{number}",
                {
                    headers => \%headers,
                    content => encode_json($payload),
                }
            );

            if ( $resp->{success} ) {
                $issue = decode_json( $resp->{content} );

                print "  Issue ($issue->{number}) - dmp:\n", dump($issue), "\n";

                print "  [   OK   ] Issue ($issue->{number}) '$issue->{title}': Issue was updated.\n";
            }
            else {
                warn "  [ Failed ] Error: $resp->{status} $resp->{reason}\n";
                print "  Response: ", $resp->{content}, "\n";

                $error_count++;
            }
        }
    }

    # Optional: Recreate comments
    if ($CREATE_COMMENTS) {
        print "  (Comment import not implemented - would need separate logic)\n";
    }

    # Rate limit protection
    sleep 1;
}

close $csv_fh;

print "\n" . "=" x 40 . "\n";
print "Issues Import complete!\n";
print "  Issues created: $created_count\n";
print "  Errors: $error_count\n";
print "  New Labels Count: $label_count\n";
print "=" x 40 . "\n";

# ============================
# Read Comment File
# ============================

open $csv_fh, "<:encoding(utf8)", $COMMENTS_FILE
  or die "Issues Import File '$COMMENTS_FILE': Read Open failed! Message: $!\n";

$csv = Text::CSV->new( { binary => 1, blank_is_undef => 1 } );

@cols    = @{ $csv->getline($csv_fh) };
$row     = {};
$issue   = {};

my $comment = {};

$created_count = 0;
$error_count   = 0;
$line_num      = 1;

print "\nStarting import...\n";

$csv->bind_columns( \@{$row}{@cols} );

while ( $csv->getline($csv_fh) ) {
    $line_num++;

    $row->{issue_title} =~ s/\\x2c/,/g;    # Restore commas

    $row->{body} =~ s/\\x0a/\n/g;          # Restore newlines
    $row->{body} =~ s/\\x2c/,/g;           # Restore commas

    # Build payload for API
    my $payload = { body => $row->{body}, };

    if ( defined $existing_issues{ $row->{issue_title} } ) {
        $issue = $existing_issues{ $row->{issue_title} };

        # Create the issue
        print "  Issue ($issue->{number}) '$issue->{title}': Comment importing ...\n";

        my $resp = $http->post(
            "https://api.github.com/repos/$OWNER/$REPO/issues/$issue->{number}/comments",
            {
                headers => \%headers,
                content => encode_json($payload),
            }
        );

        if ( $resp->{success} ) {
            $comment = decode_json( $resp->{content} );

            print "  Issue ($issue->{number}) - cmt dmp:\n", dump($comment), "\n";

            print "  [   OK   ] Issue ($issue->{number}) '$issue->{title}': Comment was posted.\n";

            $created_count++;
        }
        else {
            warn "  [ Failed ] Error: $resp->{status} $resp->{reason}\n";
            print "  Response: ", $resp->{content}, "\n";

            $error_count++;
        }
    }
    else {
        warn "  Issue ($row->{issue_number}) '$row->{issue_title}': Issue does not exist!\n";
    }

    # Rate limit protection
    sleep 1;
}

close $csv_fh;

print "\n" . "=" x 40 . "\n";
print "Comment Import complete!\n";
print "  Comments posted: $created_count\n";
print "  Errors: $error_count\n";
print "=" x 40 . "\n";

# ============================================
# HELPERS - Auxilliary Functions
# ============================================

sub trim {
    $_[0] =~ s/^\s+//;
    $_[0] =~ s/\s+$//;

    return $_[0];
}

sub parse_label {
    my ( $name, $color ) = ( $_[0], '' );

    if ( $name =~ qr/^([^\(]+) \(([^\)]+)\)/ ) {
        $name  = $1;
        $color = $2;
    }

    return ( $name, $color );
}

sub find_main_directory {
    my $current_dir =
      path(__FILE__)->parent()->absolute();    # path( Cwd::getcwd )

    while ( $current_dir->basename() ne '.github' ) {
        $current_dir = $current_dir->parent();
    }

    return $current_dir->parent();
}

