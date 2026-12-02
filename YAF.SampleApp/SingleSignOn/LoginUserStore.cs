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

using Microsoft.AspNetCore.Identity;

using YAF.Core.Identity;
using YAF.Types.Models.Identity;

/// <summary>
/// The user store of the forum with the external logins for the UserManager and SignInManager of ASP.NET Core
/// Identity. Only needed up to YAF.NET 4.1.1: from 4.1.2 on the forum store implements IUserLoginStore itself
/// (remove this class and its registration in <see cref="SingleSignOnExtensions"/> then).
/// </summary>
/// <param name="serviceLocator">The service locator of the forum.</param>
public class LoginUserStore(IServiceLocator serviceLocator) : UserStore(serviceLocator), IUserLoginStore<AspNetUsers>
{
    /// <inheritdoc />
    public Task AddLoginAsync(AspNetUsers user, UserLoginInfo login, CancellationToken cancellationToken)
    {
        return this.AddLoginAsync(user, login);
    }

    /// <inheritdoc />
    public Task RemoveLoginAsync(
        AspNetUsers user,
        string loginProvider,
        string providerKey,
        CancellationToken cancellationToken)
    {
        return this.RemoveLoginAsync(user, new UserLoginInfo(loginProvider, providerKey, null));
    }

    /// <inheritdoc />
    public Task<IList<UserLoginInfo>> GetLoginsAsync(AspNetUsers user, CancellationToken cancellationToken)
    {
        return this.GetLoginsAsync(user);
    }

    /// <inheritdoc />
    public Task<AspNetUsers> FindByLoginAsync(
        string loginProvider,
        string providerKey,
        CancellationToken cancellationToken)
    {
        return this.FindAsync(new UserLoginInfo(loginProvider, providerKey, null));
    }
}
