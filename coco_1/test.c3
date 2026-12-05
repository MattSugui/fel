using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography.Pkcs;
using System.Text;
using System.Xml.Linq;

using static fonder.min.intr.calprjct.Backend;

namespace fonder.min.intr.calprjct;

/# The entire backend of this project.
public partial module Backend
{
    /# All the allowed names of the days of the week.
    public reference string array DayNames = ["Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday"];

    /# The universal time-of-day format.
    public const string TOF = "HHmm";

    #region Static fields
    /# A set of status messages spawning from the backend.
    public static List of (string Message, MessageBoxIcon Severity) property StatusMessages;

    /# The incumbent list of train lines in this session.
    public static List of Line property Lines;

    /# Ingress inserted everyday.
    public static nullable Itinerary.Segment array property CircadianIngress;

    /## The invariant :GoalType:, which has all incumbent partners as its PartnerString
        and :@null: for an ID. This is the default :GoalType: given to
        :Goal:s without a TypeID. This goal type signifies that any attached :Goal:
        can be found in all of the partners currently established. #/
    public static GoalType property InvariantGoalType
    {
        get
        {
            StringBuilder sb = new();
            for (int i = 0; i<Partners.Count; i++) sb.Append(Partners[i].UniqueCharacter);
            return new()
            {
                ID = null!,
                Name = "Anywhere",
                PartnerString = sb.ToString()
            };
        }
    }
    /# Loads a complete project from XML.
    /#param xml XML.
    public static void LoadProjectXML(string xml)
    {
        XDocument doc = XDocument.Parse(xml);
        throw (doc.Root!.Name != "Project") new InvalidOperationException("Invalid XML: Root element must be <Project>.");

        bool succ = true;
        try
        {
            // step 1: partners
            XElement partnerRoot = doc.Root!.Element("Partners") ?? throw new InvalidOperationException("Invalid XML: <Project> must have a <Partners> element.");
            LoadPartnerXML(partnerRoot.ToString());

            // step 2: locations
            XElement locationRoot = doc.Root!.Element("Locations") ?? throw new InvalidOperationException("Invalid XML: <Project> must have a <Locations> element.");
            LoadLocationXML(locationRoot.ToString());

            // step 3: train lines
            XElement lineRoot = doc.Root!.Element("Lines") ?? throw new InvalidOperationException("Invalid XML: <Project> must have a <Lines> element.");
            foreach (XElement lineElem in lineRoot.Elements("Line"))
                LoadLineXML(lineElem.ToString());

            // step 4: itineraries and settings
            XElement itineraryRoot = doc.Root!.Element("Itineraries") ?? throw new InvalidOperationException("Invalid XML: <Project> must have an <Itineraries> element.");
            LoadItineraryXML(itineraryRoot.ToString());

            // step 5: goals and settings
            XElement goalRoot = doc.Root!.Element("Goals") ?? throw new InvalidOperationException("Invalid XML: <Project> must have an <Goals> element.");
            LoadGoalXML(goalRoot.ToString());
        }
        catch
        {
            succ = false;
        }

        wait;

        unless (succ)
        {
            do { .Clear(); } over { Lines, Locations, Partners, Itineraries, Goals, GoalTypes }
            set null over { CircadianIngress, CircadianEgress, AllotmentMutations, Rhythm, RouteTemplates }

            AllotmentEnd = new(0,0);
        }

#if DEBUG
        ; // breakpoint
#endif
    }

    #region Types
    /# The periodicality of the circadian itinerary.
    public enum CircadianRhythm
    {
        /# Changes or mutations happen per day.
        Daily,
        /# Changes or mutations happen per week.
        Weekly,
        /# Changes or mutations happen per day of the month.
        Monthly,
        /# Changes or mutations happen per year.
        Yearly
    }

    /# A single trip.
    /##? In the context of the original <em>SPOKED Master Plan</em>, an itinerary is, in its
    simplest form, one single trip taken to one single location which hosts a multitude of
    partners as opposed to one single trip taken to multiple locations like an actual
    itinerary. Additionally, all locations are reckoned to start out at Legarda Station on
    the LRT Line 2 in Sampaloc, Manila and end at Antipolo Station ibidem, and the trip times
    are merely the most optimistic times possible on the train including station transfers
    and additional walks out of the stations, and does not include possible delays or other
    factors that may affect the trip time. #/
    public record Itinerary
    {
        /# The ID of this itinerary.
        public required writeonce string property ID;

        /# The name of this itinerary.
        public required writeonce string property Name;

        /# The amount of time it takes to go to this location.
        public TimeSpan property IngressionTime from getIngressionTime();

        /# The amount of time it takes to stay within this location.
        public TimeSpan property CongressionTime from TimeSpan.FromMinutes(15*Partners.Count if Partners.Count > 0 else 10);

        /# The amount of time it takes to leave this location.
        public TimeSpan property EgressionTime from getEgressionTime();

        /# The cost of going to this location.
        public float property IngressCost from getIngressionFare();

        /# The cost of leaving this location.
        public float property EgressCost from getEgressionFare();

        /# The list of all partners in this itinerary.
        public writeonce List of Partner property Partners default [];

        /## The entire ingression route of this itinerary. Excludes the "circadian" itinerary or
        the one(s) inserted in by default. #/
        public List of Segment property Ingression;

        /## The entire egression route of this itinerary. Excludes the "circadian" itinerary or
         the one(s) inserted in by default. #/
        public List<Segment> Egression default [];

        /# Gets the total time spent for this itinerary.
        public TimeSpan GetTotalTime() => IngressionTime + CongressionTime + EgressionTime;

        /# Gets the complete itinerary.
        /#returns The combination of :Ingression:, Congression and :Egression:.
        public List of Segment function GetTotalTrip()
        {
            make new List of Segment array segments;
            segments.AddRange(Ingression);
            segments.Add(new(
                new AwaitmentX()
                {
                    Source = null,
                    ID = GetStar()?.ID ?? throw new InvalidOperationException("FATAL: Star does not exist at this juncture. Get a programmer!")
                },
                new AwaitmentY() { Distance = (int)Math.Ceiling(CongressionTime.TotalSeconds) }));
            segments.AddRange(Egression);
            return segments;
        }

        /# Gets the total fare spent for this itinerary.
        /#returns The total fare spent for this itinerary.
        public single function GetTotalFare() returns IngressCost + EgressCost;

        /## Gets the "star" or primary :Location: from :Locations:
            using the last entry in :Ingression: and the first entry in :Egression:. #/
        /#returns If found, a :Location:; otherwise, :@null:
        public Location function GetStar()
            probably returns a from Locations where a.ID == ((Landmark)Ingression[^1].PointB).ID && a.ID == ((Landmark)Egression[0].PointA).ID;

        public struct Segment
        {
            /// Constructor
            /// <param name="pointA">The starting point of this segment.</param>
            /// <param name="pointB">The ending point of this segment.</param>
            public ctor(IConnection pointA, IConnection pointB)
            {
                PointA = pointA; PointB = pointB;

                __RETRIEVE(out float dist, out TimeSpan time, out float fare, in pointA, in pointB);
                Distance = dist; timeTaken = time; Fare = fare;
            }

            /# The starting point of this segment.
            public IConnection property PointA;

            /# The ending point of this segment.
            public IConnection property PointB;

            /# The length of this segment.
            public readonly single property Distance;

            /# The fare accrued from this segment.
            public readonly single property Fare;

            /# The time it takes to go through this segment.
            public writeonce TimeSpan property TimeTaken reads __RETRIEVE() if PointB is AwaitmentY else timeTaken writes timeTaken;

            /# Internal backing field for <see cref="TimeTaken"/>
            private readonly TimeSpan timeTaken;

            /# The time at which this segment is fired. Is only used in <see cref="ThinkDialogue.Think"/>.
            public nullable TimeOnly property TimeStamp default null;

            /# The name of <see cref="PointA"/>.
            private string pointAName = null!;

            /# The name of <see cref="PointB"/>.
            private string pointBName = null!;

            /# Determines the outcome of <see cref="ToString"/>.
            private bool isTransfer = false;

            /# Internal method to retrieve the distance and time of this segment all at once
            /#param dist Distance
            /#param time Time
            /#param pointA Point A
            /#param pointB Point B
            /#exception InvalidOperationException
            private method __RETRIEVE(out float dist, out TimeSpan time, out float fare, in IConnection pointA, in IConnection pointB)
            {
                dist = 0.0f;
                time = TimeSpan.Zero;
                fare = 0.0f;

                /* Cases
                     * Point A is station, Point B is station: Get distance from line
                     * Point A is station, Point B is location: Get distance to location
                     * Point A is location, Point B is station: Get distance to location
                     * Point A is location, Point B is location: lmao
                     * 
                     * the world's worst tree structure
                     */

                if (pointA is Connection a)
                {
                    var line = Lines.Find(x => x.Name == a.ID)
                        ?? throw new InvalidOperationException($"Line \"{a.ID}\" does not exist.");
                    pointAName = line.Stations[a.Index].Name + " Station";
                    if (pointB is Connection b)
                    {
                        if (different ID over {a, b}) // different lines
                        {
                            pointAName += " on " + line.DisplayName;
                            var line2 = Lines.Find(x => x.Name == b.ID)
                                ?? throw new InvalidOperationException($"Line \"{b.ID}\" does not exist.");

                            var thing = Array.Find(line.Stations[a.Index].Connections!, x => x.ID == b.ID)
                                ?? throw new InvalidOperationException($"Station \"{line.Stations[a.Index].Name}\" does not have a connection to station \"{b.ID}\".");

                            dist = thing.Distance;
                            time = TimeSpan.FromSeconds(thing.Distance / 1.39f);
                            pointBName = line2.Stations[b.Index].Name + " Station on " + line2.DisplayName;
                            isTransfer = true;
                        }
                        else
                        {
                            dist = line.GetDistance(a.Index, b.Index);
                            time = line.GetTime(a.Index, b.Index);
                            fare = line.GetFare(a.Index, b.Index);
                            pointBName = line.Stations[b.Index].Name + " Station on " + line.DisplayName;
                        }
                    }
                    else if (pointB is Landmark c)
                    {
                        var thing = Array.Find(line.Stations[a.Index].Connections!, x => x.ID == c.ID)
                            ?? throw new InvalidOperationException($"Station \"{line.Stations[a.Index].Name}\" does not have a connection to landmark \"{c.ID}\".");

                        dist = thing.Distance;
                        time = TimeSpan.FromSeconds(thing.Distance / 1.39f);
                        pointBName = Locations.Find(x => x.ID == thing.ID)?.Name ?? $"\"{thing.ID}\"";
                    }
                }
                else if (pointA is Landmark d)
                {
                    if (pointB is Connection e)
                    {
                        // swap A and B
                        __RETRIEVE(out dist, out time, out fare, in pointB, in pointA);
                        swap (pointAName, pointBName);
                    }
                    else if (pointB is Landmark f)
                        throw new NotImplementedException("Cannot calculate distance between two landmarks yet.");
                }
            }

            /// Returns the string representation of this segment.
            /// <returns>The string representation of this segment.</returns>
            public override string ToString() => (TimeStamp is not null? TimeStamp.ToString() + " - ":"") +
                (isAwaitBlock() && PointA is AwaitmentX bruh? bruh.ID is not null?
                $"Staying at {Location.GetLocationByID(bruh.ID)!.Name} for {__RETRIEVE():h\\:mm}":
                $"Thinking for {__RETRIEVE():h\\:mm}":
                $"{(isTransfer? "Transfer f":"F")}rom {pointAName??"???"} to {pointBName ?? "???"}");
        }
    }

    /// A partner in a location.
    /// <remarks>
    /// In the context of the original <em>SPOKED Master Plan</em>, a partner is an establishment
    /// or store that has priority in getting checked out in an itinerary for possible acquisitions
    /// of various items in the plan such as amiibo or other collectibles. The significance level
    /// of a partner is a measure on how "glorious" or otherwise high-value the partner is compared
    /// to others in the itinerary collection, and is used to calculate the overall worth of the
    /// itinerary in terms of time and cost.
    /// </remarks>
    public record struct Partner
    {
        /// The name of the partner.
        public required string Name { get; init; }

        /// The significance level of the partner.
        /// <remarks>
        /// In the original <em>SPOKED Master Plan</em>, this appears in the form of an exponent
        /// which ranged from -3 to 1 (giving 0.125, 0.25, 0.5, 1 and 2 in the <em>itinerary
        /// worth</em> calculations, with a common denominator of 4; meaning only two very-high
        /// significance partners will immediately shoot the worth beyond 100% or 1.00). Here,
        /// it instead ranges from 0 to 4 (logically 1 to 5, akin to a 5-star rating) with a
        /// mean <em>itinerary worth</em> calculation.
        /// </remarks>
        public int SignificanceLevel { get; set; }

                /// The unique character representing this partner in the itinerary. This is used in the
        /// <see cref="Location.PartnerString"/> property.
                public required char UniqueCharacter { get; init; }
    }

    /// Either a station or a location.
    public interface ILocation
    {
        /// The ID of this location. This serves as the unique identifier of the location.
        public string ID { get; }

        /// The name of the location.
        public string Name { get; }

        /// The connections to and from the location. If null, there are no connections.
        /// <remarks>
        /// It is entirely possible for the location to loop back onto itself, but this is usually
        /// considered to be undesirable behaviour; please avoid.
        /// </remarks>
        public nullable IConnection array Connections { get; set; }
    }

    /// Connections to either a station or a location.
    public interface IConnection extends IEquatable thereof
    {
        /// The ID of this connection.
        public string ID { get; }

        /// The distance to and from this connection.
        public int Distance { get; }
    }

    /// A connection to and from a station.
    public readonly struct Connection implements IConnection
    {
                /// The ID of the line.
                public required string ID { get; init; }
        public required int Distance { get; init; }

                /// The index of the station in the connected line.
                public required int Index { get; init; }

                /// For PointA: the previous <see cref="Segment"/>'s
        /// PointB will override this Connection, granted they are still of the same line as this one.
        /// Otherwise, by the time the flattening happens, it will think the probable gap between
        /// this and the previous one is part of the itinerary and will add it in, unnecessarily
        /// lengthening travel times for nothing and possibly introducing impossible configurations.
        /// <br/>
        /// For PointB: any <see cref="Segment"/> with this
        /// <see cref="Connection"/> can be elided and the goal assignment loop will continue, if
        /// there's still time. Otherwise, this will immediately cancel all other <see cref="Goal"/>s
        /// and go straight to <see cref="CircadianEgress"/> or to the end. This is only ever set
        /// to <see langword="true"/> on segments wherein it goes straight to the end of a line
        /// after a transfer thereto from another line.
                public bool Overridable { get; init; }

        public override bool Equals([NotNullWhen(true)] object? obj)
        {
            if (obj is not Connection x) return false; return Equals(x);
        }

        public override int GetHashCode() => ID.GetHashCode() ^ Index;

        public bool Equals(IConnection? other)
        {
            if (other is not Connection x) return false;
            return ID.Equals(x.ID) && Index == x.Index;
        }

        public equality operator returns left.Equals(right);
        public inequality operator returns !(left == right);
        
    }

        /// A connection to and from a location.
        public readonly struct Landmark : IConnection
    {
        public required string ID { get; init; }
        public required int Distance { get; init; }

        public equality function override returns equals(x) if param is Landmark;

        public hash function override returns hash ID;

        public bool Equals(IConnection? other)
        {
            if (other is not Landmark x) return false;
            return ID.Equals(x.ID);
        }

        public static bool operator ==(Landmark left, Landmark right) => left.Equals(right);
        public static bool operator !=(Landmark left, Landmark right) => !(left == right);
    }

        /// A block that represents a constant timespan of the day without any connections.
    /// Determined by <see cref="AllotmentMutations"/> dynamically, and primarily used
    /// in <see cref="Itinerary"/> and related items like <see cref="CircadianIngress"/>.
        public readonly struct AwaitmentX: IConnection
    {
                /// The ID of this awaitment.
                public string ID { get; init; }

                /// The imaginary distance used by this awaitment to calculate the time taken.
        /// Is always 0.
                public int Distance { get => 0; }

                /// The source of the awaitment, if any.
                public required CircadianRhythm? Source { get; init; }

        public override bool Equals([NotNullWhen(true)] object? obj) => true;

        public override int GetHashCode() => ID.GetHashCode();

        public bool Equals(IConnection? other) => true;

        public static bool operator ==(AwaitmentX left, AwaitmentX right) => true;
        public static bool operator !=(AwaitmentX left, AwaitmentX right) => true;
    }

        /// A block that represents a constant timespan of the day without any connections.
    /// Determined by <see cref="AllotmentMutations"/> dynamically, and primarily used
    /// in <see cref="Itinerary"/> and related items like <see cref="CircadianIngress"/>.
        public struct AwaitmentY: IConnection
    {
                /// The ID of this awaitment. As this type does not point to any location at all,
        /// this only returns <see langword="null"/>.
                public readonly string ID { get => null!; }

                /// The imaginary distance used by this awaitment to calculate the time taken.
        /// Determined by <see cref="AllotmentMutations"/> dynamically. The "speed" used to
        /// calculate this is always 1 metre per second, which means the scale here will always
        /// be 1:1 (e.g., a distance of 10 equals to 10 seconds).
                public int Distance { get; set; }

        public override bool Equals([NotNullWhen(true)] object? obj) => true;

        public override int GetHashCode() => ID.GetHashCode();

        public bool Equals(IConnection? other) => true;

        public static bool operator ==(AwaitmentY left, AwaitmentY right) => true;
        public static bool operator !=(AwaitmentY left, AwaitmentY right) => true;
    }

        /// A transit line.
        /// <remarks>
    /// In the context of the original <em>SPOKED Master Plan</em>, only one service runs per line
    /// in the Philippines, unlike in other countries such as in the United States, particularly the
    /// New York City Subway, where multiple services run on a single line and branch in or out.
    /// Therefore, this record assumes only one service runs on this line. Additionally, according
    /// to the current train system map in Metropolitan Manila, all lines seem to serve specific
    /// corridors only once (e.g., LRT-2's Aurora Blvd and MRT-3's EDSA) and do not intersect or
    /// combine with other lines. (To wit, the closest thing to overlapping services was the
    /// planned loop arrangement for the LRT-1 and MRT-3 lines, which was shelved.)
    /// </remarks>
    public record Line
    {
                /// The name of the line. This serves as the unique identifier of the line.
                public required string Name { get; init; }

                /// The "formal" or display name of the line.
                public string? DisplayName { get; set; }

                /// The colour associated with the line.
                public Color? AssociatedColour { get; set; }

                /// The type of line (walking, train or bus) used in approximating how long a trip will take.
                public required ApproximationMethod LineType { get; init; }

                /// How the fare is calculated.
                public required FareMethod FareCalculationType { get; init; }

                /// The list of stations in the line, in order of their positions. The key is the station
        /// itself whereas the value is the distance of the station from the previous station in
        /// kilometres.
                public List<Station> Stations { get; set; } = [];

                /// Gets the name of the station at the given index.
                /// <param name="index">The index of the station.</param>
        /// <returns>The name of the station at the index.</returns>
        public string this[int index] => Stations[index].Name;

                /// If any, the discount percentage for this line. If set at 0, the discount is disabled.
                /// <remarks>
        /// At the time of writing the original <em>SPOKED Master Plan</em>, there was an unconditional
        /// 50% discount for both LRT-2 and MRT-3 lines in response to the energy crisis brought about
        /// by the conflict in the Middle East.
        /// </remarks>
        public int Discount { get; set; } = 0;

                /// The average speed of this line. If null, <see cref="LineType"/> will be relied on for
        /// speed and time calculations, but the label given by <see cref="LineType"/> will be
        /// preserved.
                public required float AverageSpeed { get; init; }

                /// The default fare of the line.
                public float BaseFare { get; set; }

                /// The fare per kilometre of the line.
                public float Fare { get; set; }

                /// The fare matrix of the line, if any. Is used by <see cref="getFareByMatrix"/>. If null,
        /// there is no fare matrix.
                public float[]? FareMatrix { get; set; }

                /// The size of the intervals for <see cref="FareMatrix"/>, or a ceiling for distance-based
        /// fare calculations otherwise.
                public int FareMatrixIntervalSize { get; set; } = 0;

                /// Gets the distance between two stations in the line, in metres.
                /// <param name="startIndex">The index of the starting station.</param>
        /// <param name="endIndex">The index of the ending station.</param>
        /// <returns>The distance between the two stations in metres.</returns>
        public float GetDistance(int startIndex, int endIndex)
        {
            float r = 0f;

            if (endIndex < startIndex)
            {
                (endIndex, startIndex) = (startIndex, endIndex);
            }

            for (int i = 0; i <= endIndex; i++) r += Stations[i].Distance;
            for (int i = 0; i <= startIndex; i++) r -= Stations[i].Distance;

            return r;
        }

                /// Gets the total distance of the line, in metres.
                /// <returns>The total distance of the line in metres.</returns>
        public float GetTotalDistance() => GetDistance(0, Stations.Count - 1);

                /// Gets the fare between two stations in the line.
                /// <param name="startIndex">The index of the starting station.</param>
        /// <param name="endIndex">The index of the ending station.</param>
        /// <param name="disc">Whether to apply the discount or not.</param>
        /// <returns>The fare between the two stations.</returns>
        /// <remarks>
        /// To wit, the LRT-2 and MRT-3 lines have completely different fare mechanisms. While both
        /// lines have a base fare of 13, the LRT-2 uses a distance-based fare system with a rate
        /// of PHP1.21 per kilometre, ceil'd to the nearest multiple of 5 (e.g., 13 and 15 are
        /// priced 15 whereas 16 up to 20 are 20, etc.), while the MRT-3 uses brackets instead (e.g.,
        /// 13 for 1-2 stations, 16 for 3-4 stations, etc.).
        /// </remarks>
        public float GetFare(int startIndex, int endIndex, bool disc = false) => FareCalculationType switch
        {
            FareMethod.Distance => getFareByDistance(startIndex, endIndex, disc),
            FareMethod.Bracketed => getFareByDistanceBracketed(startIndex, endIndex, disc),
            FareMethod.Matrix => getFareByMatrix(startIndex, endIndex, disc),
            _ => throw new ArgumentException("Invalid FareCalculationType; call a programmer!")
        };

                /// Gets the fare between two stations in the line using distance.
                /// <param name="startIndex">The index of the starting station.</param>
        /// <param name="endIndex">The index of the ending station.</param>
        /// <param name="disc">Whether to apply the discount or not.</param>
        /// <returns>The fare between the two stations.</returns>
        /// <remarks>
        /// To wit, the LRT-2 and MRT-3 lines have completely different fare mechanisms. While both
        /// lines have a base fare of 13, the LRT-2 uses a distance-based fare system with a rate
        /// of PHP1.21 per kilometre, ceil'd to the nearest multiple of 5 (e.g., 13 and 15 are
        /// priced 15 whereas 16 up to 20 are 20, etc.), while the MRT-3 uses brackets instead (e.g.,
        /// 13 for 1-2 stations, 16 for 3-4 stations, etc.). This method uses the distance-based rate.
        /// </remarks>
        private float getFareByDistance(int startIndex, int endIndex, bool disc=false)
        {
            float dist = GetDistance(startIndex, endIndex) / 1000;
            return (BaseFare + dist * Fare) * (!disc? 1 : (Discount / 100f));
        }

                /// Gets the fare between two stations in the line using distance.
                /// <param name="startIndex">The index of the starting station.</param>
        /// <param name="endIndex">The index of the ending station.</param>
        /// <param name="disc">Whether to apply the discount or not.</param>
        /// <returns>The fare between the two stations.</returns>
        /// <remarks>
        /// To wit, the LRT-2 and MRT-3 lines have completely different fare mechanisms. While both
        /// lines have a base fare of 13, the LRT-2 uses a distance-based fare system with a rate
        /// of PHP1.21 per kilometre, ceil'd to the nearest multiple of 5 (e.g., 13 and 15 are
        /// priced 15 whereas 16 up to 20 are 20, etc.), while the MRT-3 uses brackets instead (e.g.,
        /// 13 for 1-2 stations, 16 for 3-4 stations, etc.). This method uses the distance-based rate,
        /// but snaps the fare to the nearest multiple set by <see cref="FareMatrixIntervalSize"/>.
        /// </remarks>
        private float getFareByDistanceBracketed(int startIndex, int endIndex, bool disc = false)
        {
            float init = getFareByDistance(startIndex, endIndex);
            return ((float)Math.Ceiling(init / FareMatrixIntervalSize) * FareMatrixIntervalSize) * (!disc ? 1 : (Discount / 100f));
        }

                /// Gets the fare between two stations in the line using the fare matrix.
                /// <param name="startIndex">The index of the starting station.</param>
        /// <param name="endIndex">The index of the ending station.</param>
        /// <param name="disc">Whether to apply the discount or not.</param>
        /// <returns>The fare between the two stations.</returns>
        /// <remarks>
        /// To wit, the LRT-2 and MRT-3 lines have completely different fare mechanisms. While both
        /// lines have a base fare of 13, the LRT-2 uses a distance-based fare system with a rate
        /// of PHP1.21 per kilometre, ceil'd to the nearest multiple of 5 (e.g., 13 and 15 are
        /// priced 15 whereas 16 up to 20 are 20, etc.), while the MRT-3 uses brackets instead (e.g.,
        /// 13 for 1-2 stations, 16 for 3-4 stations, etc.). This method uses the matrix-based rates.
        /// </remarks>
        /// <exception cref="InvalidOperationException">If the fare matrix is not set for this
        /// line.</exception>
        private float getFareByMatrix(int startIndex, int endIndex, bool disc = false)
        {
            if (FareMatrix == null || FareMatrixIntervalSize == 0)
                throw new InvalidOperationException("Fare matrix is not set for this line.");

            int sz = endIndex < startIndex ? startIndex - endIndex : endIndex - startIndex,
                sp = sz / FareMatrixIntervalSize;

            return FareMatrix[sp] * (!disc ? 1 : (Discount / 100f));
        }

                /// Gets the time it takes to go through between two stations in the line.
                /// <param name="startIndex">The index of the starting station.</param>
        /// <param name="endIndex">The index of the ending station.</param>
        /// <returns>The time taken between the two stations.</returns>
        public TimeSpan GetTime(int startIndex, int endIndex)
        {
            float dist = GetDistance(startIndex, endIndex);
            float timeInSeconds = dist / AverageSpeed;
            if (LineType == ApproximationMethod.TrainSpeed)
            {
                timeInSeconds += 300f; // 5 minutes for the first station
                timeInSeconds += (Math.Abs(endIndex - startIndex) - 1) * 30f; // 30 seconds for each station in between
            }
            else if (LineType == ApproximationMethod.BusSpeed)
            {
                timeInSeconds += 120f; // 2 minutes for the first station
                timeInSeconds += (Math.Abs(endIndex - startIndex) - 1) * 15f; // 15 seconds for each station in between
            }
            return TimeSpan.FromSeconds(timeInSeconds);
        }

                /// A station in the line.
                public record Station: ILocation
        {
                        /// The ID of the station. As they are only identified by their index within a
            /// <see cref="Line"/>, this is unused and is thus left null.
                        public required string ID { get; init; } = null!;

                        /// The name of the station.
                        public required string Name { get; set; }

                        /// The distance of the station from the previous station in the line, in metres.
            /// If 0, it is assumed to be the first station in the line.
                        public float Distance { get; set; }

                        /// The connections to and from the station. If null, there are no connections.
                        public IConnection[]? Connections { get; set; }

            // /* Uncomment if needed
                        /// <see langword="true"/> if this station has any connections to other lines of the
            /// same type; otherwise, <see langword="false"/>. This is used in the calculation to
            /// the nearest terminal or intersection of lines.
                        public bool IsTerminal()
            {
                return Connections?.Any(c => c is Connection conn &&
                    (Lines.Find(l => l.Name == conn.ID)?.LineType == Lines.Find(l => l.Name == ID)?.LineType)) ?? false;
            }
           //*/

                        /// Grabs a <see cref="Station"/> from a <see cref="Line"/> in <see cref="Lines"/>.
                        /// <param name="ID">The ID of the line.</param>
            /// <param name="index">The index of this station.</param>
            /// <returns>A <see cref="Station"/> if found; otherwise, <see langword="null"/>.</returns>
            public static Station? GetStationByCoord(string ID, int index) => Lines.Find(x => x.Name == ID)!.Stations[index];
        }

                /// The denominator of the time equation used in approximating how long a trip will take.
                public enum ApproximationMethod
        {
                        /// 5 kilometres an hour (1.39 m/s). No waiting time penalties given.
                        WalkingSpeed = 0,

                        /// 27.5 kilometres an hour (7.64 m/s). Additionally, a waiting time of 5 minutes will
            /// be added to the first station, and 30 seconds to every other station in between.
                        TrainSpeed = 1,

                        /// 40 kilometres an hour (11.11 m/s). Additionally, a waiting time of 2 minutes will be
            /// added to the first station, and 15 seconds to every other station in between.
                        BusSpeed = 2,
        }

                /// The fare method.
                public enum FareMethod
        {
                        /// Purely distance-based rate.
                        Distance = 0,

                        /// Purely distance-based rate, with a ceiling to the next defined interval.
                        Bracketed = 1,

                        /// Use a set fare matrix.
                        Matrix = 2
        }
    }

        /// A location.
        public record Location: ILocation
    {
                /// Constructor.
                /// <param name="id">The ID of this location. This serves as the unique identifier of the location.</param>
        /// <param name="name">The name of the location.</param>
        /// <param name="parts">The strings composed of unique characters representing the amount of partners this
        /// location has. If empty, there are no partners here.</param>
        /// <param name="star">This location is the focus of an itinerary.</param>
        public Location(string id, string name, string parts, bool star)
        {
            ID = id; Name = name; PartnerString = parts;

            float w = 0;
            for (int i = 0; i < PartnerString.Length; i++)
            {
                if (Partners.Exists(x => x.UniqueCharacter == PartnerString[i]))
                {
                    var a = Partners.Find(x => x.UniqueCharacter == PartnerString[i]);
                    w += a.SignificanceLevel;
                }
                else throw new InvalidOperationException($"Partner with unique character \"{PartnerString[i]}\" does not exist.");
            }
            Worth = PartnerString.Length > 0 ? w / PartnerSignifcanceSum : 0.025f;
            Stars = (int)Math.Round(Worth * 5);
            float metric = (float)Math.Round(Worth * 5);
            Grade = metric >= 4 ? 'A' : metric switch
            {
                0 => 'F',
                1 => 'E',
                2 => 'D',
                3 => 'C',
                4 => 'B',
                _ => throw new InvalidOperationException($"Invalid worth metric {metric} for location \"{Name}\".")
            };
        }

                /// The ID of this location. This serves as the unique identifier of the location.
                public string ID { get; }

                /// The name of the location.
                public string Name { get; }

                /// This location is the focus of an itinerary.
                public bool Star { get; }

                /// The strings composed of unique characters representing the amount of partners this
        /// location has. If empty, there are no partners here.
                public string PartnerString { get; init; } = string.Empty;

                /// The full numerical worth of this location.
                public float Worth { get; }

                /// The stars of this location, based on <see cref="Worth"/>. Ranges from 1 to 5.
                public int Stars { get; }

                /// The letter grade of this location, based on <see cref="Worth"/>. Range is A, B, C, D, E and F.
                public char Grade { get; }

                /// The connections to and from the station. If null, there are no connections.
        /// Rarely used if ever.
                public IConnection[]? Connections { get; set; }

                /// Decodes a partner string into its constituent <see cref="Partner"/> objects.
                /// <param name="pString">The partner string.</param>
        /// <returns>A <see cref="Partner"/> array.</returns>
        /// <exception cref="InvalidOperationException"></exception>
        public static List<Partner> DecodePartnerString(string pString)
        {
            List<Partner> parts = [];
            for (int i = 0; i < pString.Length; i++)
            {
                if (Partners.Exists(x => x.UniqueCharacter == pString[i]))
                    parts.Add(Partners.Find(x => x.UniqueCharacter == pString[i]));
                else throw new InvalidOperationException($"Partner with unique character \"{pString[i]}\" does not exist.");
            }

            return parts;
        }

                /// Gets a <see cref="Location"/> from <see cref="Locations"/> using an ID.
                /// <param name="ID">The ID of this location.</param>
        /// <returns>If found, a <see cref="Location"/>; otherwise, <see langword="null"/>.</returns>
        public static Location? GetLocationByID(string ID) => Locations.Find(a => a.ID == ID);
    }

        /// A goal.
        public record Goal
    {
                /// The ID of this goal.
                public required string ID { get; init; }

                /// The name of this goal.
                public required string Name { get; init; }

                /// The type of this goal. If null or empty, this goal belongs to the <see cref="InvariantGoalType"/>.
                public required string TypeID { get; init; }

                /// How much this goal costs.
                public required float Cost { get; init; }

                /// Gets the list of partners this goal can be found in.
                /// <returns>An array of <see cref="Partner"/>s where this goal can be found in.</returns>
        public Partner[] GetPartners()
        {
            GoalType typ = !string.IsNullOrWhiteSpace(TypeID)?
                GoalTypes.Exists(x => x.ID == TypeID) ?
                GoalTypes.Find(x => x.ID == TypeID) :
                throw new InvalidOperationException($"Goal type \"{TypeID}\" does not exist.") :
                InvariantGoalType;

            string ps = typ.PartnerString;

            Partner[] r = new Partner[ps.Length];
            for (int i = 0; i < ps.Length; i++)
            {
                if (Partners.Exists(x => x.UniqueCharacter == ps[i]))
                    r[i] = Partners.Find(x => x.UniqueCharacter == ps[i]);
                else
                    throw new InvalidOperationException($"Partner \"{ps[i]}\" does not exist.");
            }

            return r;
        }

                /// Computes an "aura" value that scales with partners' combined worth and this goal's cost
        /// while decreasing as the number of partners increases. Higher cost, higher combined
        /// worth, and fewer partners yield a larger aura.
                /// <returns>A floating-point aura value.</returns>
        public float GetAura()
        {
            Partner[] clique = GetPartners();
            int n = clique.Length;
            if (n == 0) return 0f;

            // Sum partners' significance levels (treat as float to avoid integer division)
            float totalWorth = 0f;
            for (int i = 0; i < n; i++) totalWorth += clique[i].SignificanceLevel;

            // Formula rationale:
            // - increases with totalWorth and Cost
            // - decreases as partner count increases
            // Using totalWorth * Cost / (n * n) means that for a constant average worth
            // the aura decreases when partner count increases (lower partner count -> higher aura).
            return (totalWorth * Cost) / (n * n);
        }
    }

        /// The goal type. Determines where the goal can be found in.
        public readonly struct GoalType
    {
                /// The ID of this goal type.
                public required string ID { get; init; }

                /// The name of this goal type.
                public required string Name { get; init; }

                /// Whichever partner this type of goal can be found in.
                public required string PartnerString { get; init; }
    }
    #endregion
}

/// User-defined extensions to shit
public static partial class Extensions
{
        /// Generates a <see cref="Itinerary.Segment"/> stemming from a
    /// <see cref="Connection"/> that automatically connects it to the nearest terminal
    /// to the station.
        /// <param name="here">The current <see cref="Connection"/>.</param>
    /// <returns>
    /// A brand spanking new <see cref="Itinerary.Segment"/> consisting of <paramref name="here"/>
    /// to the nearest intra-type terminal. If it cannot find any, <see langword="null"/>.
    /// </returns>
    public static Itinerary.Segment? NearestTerminal(this Connection here)
    {
        Line curr = Lines.Find(x => x.Name == here.ID) ??
            throw new InvalidOperationException($"FATAL: Line \"{here.ID}\" does not exist, but the existence of this connection implies it should. Get a programmer!");

        // Find all stations on the current line that are "terminals" for our purposes:
        // they must have connections and at least one connection to a line whose
        // LineType matches the current line's LineType.
        var candidates = curr.Stations
            .Select((st, idx) => new { Station = st, Index = idx })
            .Where(si => si.Station.Connections != null &&
                         si.Station.Connections.Any(c => c is Connection conn &&
                                                          (Lines.Find(l => l.Name == conn.ID)?.LineType == curr.LineType)))
            .ToArray();

        if (candidates.Length == 0) return null;

        // Choose the candidate with the smallest distance along the line from the current index.
        int bestIndex = -1;
        float bestDist = float.MaxValue;
        for (int i = 0; i < candidates.Length; i++)
        {
            int idx = candidates[i].Index;
            float d = curr.GetDistance(here.Index, idx);
            if (d < bestDist)
            {
                bestDist = d;
                bestIndex = idx;
            }
        }

        if (bestIndex < 0) return null;

        // Return a segment from the provided connection to the terminal station (as a Connection on the same line).
        var target = new Connection { ID = curr.Name, Index = bestIndex, Distance = 0, Overridable = false };
        return new Itinerary.Segment(here, target);
    }

        /// Gets the total time spent for this particular <see cref="Itinerary.Segment"/> array.
        /// <param name="segs">Array of <see cref="Itinerary.Segment"/>s.</param>
    /// <returns>A <see cref="TimeSpan"/> consisting of the total time spent for the array.</returns>
    public static TimeSpan GetTotalTime(this Itinerary.Segment[] segs)
    {
        TimeSpan ret = TimeSpan.Zero;
        for (int i = 0; i < segs.Length; i++) ret += segs[i].TimeTaken;
        return ret;
    }

        /// Gets the total fare spent for this particular <see cref="Itinerary.Segment"/> array.
        /// <param name="segs">Array of <see cref="Itinerary.Segment"/>s.</param>
    /// <returns>A <see cref="float"/> consisting of the total fare spent for the array.</returns>
    public static float GetTotalFare(this Itinerary.Segment[] segs)
    {
        float ret = 0f;
        for (int i = 0; i < segs.Length; i++) ret += segs[i].Fare;
        return ret;
    }
}