using System.Collections.Generic;
using Pulumi;
using Pulumi.Aws.CloudWatch;
using Pulumi.Aws.LB;
using Pulumi.Aws.Sns;
using Pulumi.Aws.Ssm;

return await Deployment.RunAsync(() =>
{
    const string environment = "streetcode-staging";

    // Elastic Beanstalk generates the names, so both are found by its tag
    var tags = new Dictionary<string, string> { ["elasticbeanstalk:environment-name"] = environment };
    var loadBalancer = GetLoadBalancer.Invoke(new() { Tags = tags });
    var targetGroup = GetTargetGroup.Invoke(new() { Tags = tags });

    // The address is personal data: it stays in SSM, not in git
    var email = GetParameter.Invoke(new() { Name = "/streetcode/staging/alert_email" });

    var topic = new Topic("alerts", new() { Name = $"{environment}-alerts" });

    _ = new TopicSubscription("alerts-email", new()
    {
        Topic = topic.Arn,
        Protocol = "email",
        Endpoint = email.Apply(e => e.Value),
    });

    var albDimensions = new InputMap<string>
    {
        ["LoadBalancer"] = loadBalancer.Apply(lb => lb.ArnSuffix),
    };

    Alarm(
        "alb-5xx",
        "The API answered with 5xx more than 5 times in 5 minutes",
        "AWS/ApplicationELB", "HTTPCode_Target_5XX_Count", "Sum",
        "GreaterThanThreshold", 5, periods: 1, albDimensions);

    Alarm(
        "unhealthy-hosts",
        "An instance fails the load balancer health check for 10 minutes",
        "AWS/ApplicationELB", "UnHealthyHostCount", "Maximum",
        "GreaterThanThreshold", 0, periods: 2,
        new InputMap<string>
        {
            ["LoadBalancer"] = loadBalancer.Apply(lb => lb.ArnSuffix),
            ["TargetGroup"] = targetGroup.Apply(tg => tg.ArnSuffix),
        });

    // SQL Server Express has 20 GB of storage
    Alarm(
        "rds-free-storage",
        "Less than 2 GB of free storage in the database",
        "AWS/RDS", "FreeStorageSpace", "Minimum",
        "LessThanThreshold", 2d * 1024 * 1024 * 1024, periods: 1,
        new InputMap<string> { ["DBInstanceIdentifier"] = environment });

    return new Dictionary<string, object?> { ["topicArn"] = topic.Arn };

    void Alarm(
        string name, string description, string ns, string metric, string statistic,
        string comparison, double threshold, int periods, InputMap<string> dimensions)
    {
        _ = new MetricAlarm(name, new()
        {
            Name = $"{environment}-{name}",
            AlarmDescription = description,
            Namespace = ns,
            MetricName = metric,
            Statistic = statistic,
            ComparisonOperator = comparison,
            Threshold = threshold,
            Period = 300,
            EvaluationPeriods = periods,
            Dimensions = dimensions,
            // No data means no requests or a stopped environment, not a failure
            TreatMissingData = "notBreaching",
            AlarmActions = { topic.Arn },
            OkActions = { topic.Arn },
        });
    }
});
