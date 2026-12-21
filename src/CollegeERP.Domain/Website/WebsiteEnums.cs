namespace CollegeERP.Domain.Website;

public enum WebsitePublishStatus
{
    Draft = 0,
    InReview = 1,
    Published = 2,
    Archived = 3
}

public enum WebsiteContentType
{
    News = 0,
    Event = 1,
    Announcement = 2
}

public enum WebsiteMediaType
{
    Photo = 0,
    Video = 1
}

public enum WebsiteNavLocation
{
    Header = 0,
    Footer = 1
}

public enum ContactInquiryStatus
{
    New = 0,
    InProgress = 1,
    Resolved = 2,
    Spam = 3
}
