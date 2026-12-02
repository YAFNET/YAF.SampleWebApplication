/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
 * https://www.yetanotherforum.net/
 *
 * Licensed to the Apache Software Foundation (ASF) under one
 * or more contributor license agreements.  See the NOTICE file
 * distributed with this work for additional information
 * regarding copyright ownership.  The ASF licenses this file
 * to you under the Apache License, Version 2.0 (the
 * "License"); you may not use this file except in compliance
 * with the License.  You may obtain a copy of the License at

 * https://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

namespace YAF.SampleApp.SingleSignOn;

/// <summary>
/// The configuration section "OpenIdConnect": the provider of the single sign-on.
/// </summary>
public class OpenIdConnectSettings
{
    /// <summary>
    /// The name of the configuration section.
    /// </summary>
    public const string SectionName = "OpenIdConnect";

    /// <summary>
    /// Gets or sets a value indicating whether the users sign in at the provider instead of the forum login.
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// Gets or sets the address of the provider (its discovery document is read from
    /// <c>{Authority}/.well-known/openid-configuration</c>).
    /// </summary>
    public string Authority { get; set; }

    /// <summary>
    /// Gets or sets the client id of the application at the provider.
    /// </summary>
    public string ClientId { get; set; }

    /// <summary>
    /// Gets or sets the client secret (keep it in the user secrets or an environment variable, not in appsettings.json).
    /// </summary>
    public string ClientSecret { get; set; }

    /// <summary>
    /// Gets or sets the name of the provider.
    /// </summary>
    public string DisplayName { get; set; } = "OpenID Connect";

    /// <summary>
    /// Gets or sets the scopes, by default "openid", "profile" and "email" (the forum needs the e-mail address).
    /// </summary>
    public string[] Scopes { get; set; } = [];

    /// <summary>
    /// Gets or sets a value indicating whether the first login links an existing account with the same e-mail address,
    /// if the provider confirmed the address (claim email_verified), e.g. the admin account of the install wizard.
    /// Only for a provider you trust to confirm the addresses.
    /// </summary>
    public bool LinkAccountsByVerifiedEmail { get; set; } = true;
}
