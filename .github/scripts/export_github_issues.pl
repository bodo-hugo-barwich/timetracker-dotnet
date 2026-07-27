#!/usr/bin/perl

use strict;
use warnings;
use utf8;

use Path::Tiny;
use HTTP::Tiny;
use JSON       qw(decode_json);
use Data::Dump qw(dump);
use Text::CSV;

sub find_main_directory {
    my $current_dir = path(__FILE__)->parent()->absolute();    # path( Cwd::getcwd )

    while ( $current_dir->basename() ne '.github' ) {
        $current_dir = $current_dir->parent();
    }

    return $current_dir->parent();
}

# ============================
# CONFIGURATION - Configuration Loading
# ============================

my $main_dir   = find_main_directory();
my $github_dir = $main_dir->child('.github');

# Priority: 1) ENV vars, 2) YAML config, 3) Interactive prompt
my ( $GITHUB_TOKEN, $OWNER, $REPO, $ISSUES_FILE, $COMMENTS_FILE );

# Load from environment variables (highest priority)
if ( $ENV{GITHUB_TOKEN} && $ENV{GITHUB_OWNER} && $ENV{GITHUB_REPO} ) {
    $GITHUB_TOKEN  = $ENV{GITHUB_TOKEN};
    $OWNER         = $ENV{GITHUB_OWNER};
    $REPO          = $ENV{GITHUB_REPO};
    $ISSUES_FILE   = $ENV{GITHUB_ISSUES};
    $COMMENTS_FILE = $ENV{GITHUB_COMMENTS};
}

# Load from YAML config file
elsif ( $github_dir->child('.export_config.yaml')->exists() ) {
    eval {
        require YAML;
        YAML->import;

        my $cfg = YAML::LoadFile( $github_dir->child('.export_config.yaml')->stringify() );

        $GITHUB_TOKEN  = $cfg->{token};
        $OWNER         = $cfg->{owner};
        $REPO          = $cfg->{repo};
        $ISSUES_FILE   = $cfg->{issues_file};
        $COMMENTS_FILE = $cfg->{comments_file};
    };

    warn "YAML load failed: $@" if $@;
}
elsif ( $github_dir->child('export_config.yml')->exists() ) {
    eval {
        require YAML;
        YAML->import;

        my $cfg = YAML::LoadFile( $github_dir->child('export_config.yml')->stringify() );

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

# ============================
# HTTP Client Setup
# ============================

my $http    = HTTP::Tiny->new( agent => 'GitHub-Issues-Export-Script' );
my %headers = (
    'Accept'               => 'application/vnd.github+json',
    'X-GitHub-Api-Version' => '2026-03-10',
    'Authorization'        => "Bearer $GITHUB_TOKEN",
);

# ============================
# Fetch all Issues
# ============================

my $url  = "https://api.github.com/repos/$OWNER/$REPO/issues?state=all&sort=created&direction=asc&per_page=100&page=";
my $page = 1;
my @all_issues;
my @issue_comments;

print "* Fetching issues ...\n";

while (1) {
    my $response = $http->get( $url . $page, { headers => \%headers } );

    if ( !$response->{success} ) {
        die "Issues Page ($page): Fetch failed with [$response->{status}] '$response->{reason}'\n" . "Response: ",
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

# ============================
# Issues CSV Export
# ============================

my @columns =
  qw(number title user assignees state state_reason labels body comments pull_request created_at updated_at closed_at closed_by);

# Prepare CSV writer
open my $csv_fh, ">:encoding(utf8)",
  $ISSUES_FILE || die "Issues Output File '$ISSUES_FILE': Write Open failed! Message: $!\n";

my $csv = Text::CSV->new( { binary => 1 } );

# Write CSV header
$csv->say( $csv_fh, \@columns );

# Write issue data
for my $issue (@all_issues) {
    my @row;

    for my $col (@columns) {
        my $val = $issue->{$col};

        # Handle nested/complex fields
        if ( $col eq 'user' ) {
            $val = $issue->{user}{login} // '';
        }
        elsif ( $col eq 'closed_by' ) {
            $val = $issue->{closed_by}{login} // '';
        }
        elsif ( $col eq 'assignees' ) {
            $val = join( ',', map { $_->{login} } @$val ) if ref $val eq 'ARRAY';
        }
        elsif ( $col eq 'pull_request' ) {
            $val = 'merged: ' . $issue->{pull_request}{merged_at} // 'open' if ref $val eq 'HASH';
        }
        elsif ( $col eq 'state_reason' ) {
            $val //= 'merged'
              if $issue->{state} eq 'closed' && defined $issue->{pull_request} && $issue->{pull_request}{merged_at};
        }
        elsif ( $col eq 'labels' ) {
            $val = join( ',', map { $_->{name} . ' (' . $_->{color} . ')' } @$val ) if ref $val eq 'ARRAY';
        }
        elsif ( $col eq 'body' || $col eq 'title' ) {
            $val //= '';
            $val =~ s/\r?\n/\\x0a/g;   # Escape newlines for CSV safety
            $val =~ s/,/\\x2c/g;         # Replace commas to prevent CSV issues
            $val =~ s/ \$/ \\\$/g;   # escape ` $ ` signs
            $val =~ s/ #/ \\#/g;     # escape ` # ` signs comments in CSV
        }

        push @row, $val // '';
    }

    if ( $issue->{comments} ) {
        push @issue_comments, ( { issue_number => $issue->{number}, issue_title => $issue->{title}, total => $issue->{comments} } );
    }

    $csv->say( $csv_fh, \@row );
}

close $csv_fh;

print "\nIssues Output File '$ISSUES_FILE': Export was completed.\n";
print "Total issues exported: ", scalar(@all_issues), "\n";

# ============================
# Fetch all Comments
# ============================

my $url_template =
  "https://api.github.com/repos/ev-bodo/timetracker-dotnet/issues/<issue_number>/comments?sort=created&direction=asc";
my @all_comments = ();

print "* Fetching comments ...\n";

for my $issue_comments (@issue_comments) {
    print "Issue ($issue_comments->{issue_number}) Comments: Fetching ...\n";

    ( $url = $url_template ) =~ s/<issue_number>/$issue_comments->{issue_number}/;

    my $response = $http->get( $url, { headers => \%headers } );

    if ( !$response->{success} ) {
        die
"Issue ($issue_comments->{issue_number}) Comments: Fetch failed with [$response->{status}] '$response->{reason}'\n"
          . "Response: ", substr( $response->{content}, 0, 200 ), "\n";
    }

    my $comments = decode_json( $response->{content} );

    print "  Comments - dmp:\n", dump($comments), "\n";

    last unless @$comments;

    for my $comment (@$comments) {
        $comment->{issue_number} = $issue_comments->{issue_number};
        $comment->{issue_title} = $issue_comments->{issue_title};
    }

    push @all_comments, @$comments;
    print "  Issue ($issue_comments->{issue_number}): fetched ", scalar(@$comments), " comments (total: ",
      scalar(@all_comments), ")\n";
}

# ============================
# Comments CSV Export
# ============================

@columns = qw(issue_number issue_title user body created_at updated_at);

# Prepare CSV writer
open $csv_fh, ">:encoding(utf8)",
  $COMMENTS_FILE || die "Comments Output File '$COMMENTS_FILE': Write Open failed! Message: $!\n";

$csv = Text::CSV->new( { binary => 1 } );

# Write CSV header
$csv->say( $csv_fh, \@columns );

# Write issue data
for my $comment (@all_comments) {
    my @row;

    for my $col (@columns) {
        my $val = $comment->{$col};

        # Handle nested/complex fields
        if ( $col eq 'user' ) {
            $val = $comment->{user}{login} // '';
        }
        elsif ( $col eq 'body' ) {
            $val //= '';
            $val =~ s/\r?\n/\\x0a/g;   # Escape newlines for CSV safety
            $val =~ s/,/\\x2c/g;         # Replace commas to prevent CSV issues
            $val =~ s/ \$/ \\\$/g;   # escape ` $ ` signs
            $val =~ s/ #/ \\#/g;     # escape ` # ` signs comments in CSV
        }

        push @row, $val // '';
    }

    $csv->say( $csv_fh, \@row );
}

close $csv_fh;

print "\nComments Output File '$COMMENTS_FILE': Export was completed.\n";
print "Total Comments exported: ", scalar(@all_comments), "\n";
